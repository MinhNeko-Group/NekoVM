//! QMP client.
//!

use serde_json::json;
use tokio::{
	io::{AsyncReadExt, AsyncWriteExt},
	sync::{mpsc, oneshot},
};

use super::{actor, result, types};

/// A client for the Qemu Machine Protocol (also known as QMP).
/// Generic so it works with any Tokio stream type (which fits QEMU's ability to run
/// QMP across many protocols). Currently isn't very typesafe but whatever.
///
/// This struct is essentially a handle to an actor.
/// I might maybe refactor this or make some generic "actor" thingmabob but for now
/// it's all in here.
#[derive(Clone)]
pub struct Client {
	tx: mpsc::Sender<actor::QmpActorMessage>,
}

impl Client {
	/// Creates a new QMP client.
	///
	/// ## Notes
	/// The stream provided **MUST NOT** have been shut down before being provided (besides, why would you even do that?)
	///
	/// ## Example usage
	///
	/// ```rust
	/// use tokio::net::UnixStream;
	/// 
	/// async fn client_create() {
	/// 	let stream = UnixStream::connect("/ferris/qemu/mon01.sock")
	///			.await
	///			.expect("Could not connect to QMP socket");
	///
	/// 	let client = cvm12_rs::qmp::Client::new(stream);
	/// }
	/// ```
	pub fn new<S>(socket: S) -> Self
	where
		S: AsyncReadExt + AsyncWriteExt + Unpin + Send + 'static,
	{
		Self {
			tx: actor::QmpClientActor::spawn_actor(socket),
		}
	}

	// TODO handle errors properly

	/// Closes this client. All in-flight event channels will be closed, all commands will fail to complete,
	/// and the server socket will be closed. A new [Client] will need to be created to reconnect.
	pub async fn close(&self) -> result::Result<()> {
		let _ = self.tx.send(actor::QmpActorMessage::QmpDoClose {}).await;
		Ok(())
	}

	/// Handshakes QMP with the server. This **MUST** be the first operation done after creating the client.
	pub async fn handshake(&self) -> result::Result<types::QmpHandshake> {
		let (tx, rx) = oneshot::channel();

		let _ = self
			.tx
			.send(actor::QmpActorMessage::QmpDoHandshake { tx: tx })
			.await;
		match rx.await {
			Ok(res) => res,
			// FIXME: add an arm for this in QmpError
			Err(_err) => Err(result::QmpError::GeneralFail),
		}
	}

	// FIXME: QMP errors should bubble out into an Rust error,
	// for now this isn't done.

	/// Executes a single QMP command.
	pub async fn execute(
		&self,
		command: String,
		arguments: Option<serde_json::Value>,
	) -> result::Result<serde_json::Value> {
		let (tx, rx) = oneshot::channel();

		let _ = self
			.tx
			.send(actor::QmpActorMessage::QmpDoSend {
				command: command,
				arguments: arguments.clone(),
				tx: tx,
			})
			.await;

		match rx.await {
			Ok(res) => Ok(res),
			// See above FIXME
			Err(_err) => Err(result::QmpError::GeneralFail),
		}
	}

	/// Executes a HMP (QEMU Monitor) command.
	pub async fn execute_hmp(&self, hmp_line: String) -> result::Result<String> {
		let res = self
			.execute(
				"human-monitor-command".into(),
				Some(json!({
					"command-line": hmp_line
				})),
			)
			.await?;

		// This is very nasty, but this property is always set as a string.
		// I'll fix this later I promise
		Ok(String::from(res["return"].as_str().unwrap()))
	}

	/// Subscribes to a QMP event with the given event name.
	/// Returns the recvieving arm of a [mpsc::channel] which will recieve
	/// the JSON event payloads when an event is sent by the server.
	pub async fn subscribe_to_event(
		&self,
		event_name: String,
	) -> result::Result<mpsc::Receiver<serde_json::Value>> {
		let (tx, rx) = mpsc::channel(8);

		let _ = self
			.tx
			.send(actor::QmpActorMessage::QmpSubscribeToEvent {
				event_name: event_name,
				tx: tx,
			})
			.await;

		// give the user their rx
		Ok(rx)
	}
}
