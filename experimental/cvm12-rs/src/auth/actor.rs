use reqwest::ClientBuilder;
use tokio::sync::{mpsc, oneshot};

use super::{result, types};

/// User agent for the auth actor
static AUTH_USER_AGENT: &str = concat!(env!("CARGO_PKG_NAME"), "/", env!("CARGO_PKG_VERSION"));

#[derive(Debug)]
pub(crate) enum AuthActorMessage {
	Shutdown,

	Authenticate {
		session_token: String,
		ip: String,

		// Oneshot response
		tx: oneshot::Sender<types::AuthJoinResponse>,
	},
}

pub(crate) struct AuthActor {
	http_client: reqwest::Client,

	auth_server_url: String,
	secret_key: String,

	rx: mpsc::Receiver<AuthActorMessage>,
}

impl AuthActor {
	fn new(auth_url: String, secret: String, rx: mpsc::Receiver<AuthActorMessage>) -> Self {
		let client = ClientBuilder::new()
			.user_agent(AUTH_USER_AGENT)
			.build()
			.expect("Failed to build HTTP client for CvmAuth");

		Self {
			http_client: client,
			auth_server_url: auth_url,
			secret_key: secret,
			rx,
		}
	}

	async fn authenticate(
		&mut self,
		session_token: String,
		ip: String,
	) -> result::Result<types::AuthJoinResponse> {
		let request_json = types::AuthJoinBody {
			secret_key: self.secret_key.clone(),
			session_token: session_token,
			ip: ip,
		};

		let raw_response = self
			.http_client
			.post(format!("{}/api/v1/join", self.auth_server_url))
			.json(&request_json)
			.send()
			.await?
			.error_for_status()?;

		// TODO: Convert JSON error to result::Error arm at some point so that we can match for those errors later >_<
		// also it's just a good idea
		let deserialized_response = raw_response.json::<types::AuthJoinResponse>().await?;

		Ok(deserialized_response)
	}

	/// Actor runloop.
	async fn run(mut self) -> result::Result<()> {
		while let Some(msg) = self.rx.recv().await {
			match msg {
				// simply break out to shut down the actor.
				AuthActorMessage::Shutdown => break,

				AuthActorMessage::Authenticate {
					session_token,
					ip,
					tx,
				} => {
					let _ = tx.send(self.authenticate(session_token, ip).await?);
				}
			}
		}
		Ok(())
	}

	/// Helper function to spawn the actor.
	pub(crate) fn spawn_actor(auth_url: String, secret: String) -> mpsc::Sender<AuthActorMessage> {
		let (tx, rx) = mpsc::channel(8);
		let inner = AuthActor::new(auth_url, secret, rx);

		tokio::spawn(async move {
			match inner.run().await {
				Ok(()) => {}
				Err(error) => {
					tracing::error!("error in auth actor runloop: {error}");
				}
			}
		});

		tx
	}
}
