use super::{actor, result, types};
use tokio::sync::{mpsc, oneshot};

/// A client for CVMAuth on the server side.
/// This allows authorizing users.
#[derive(Clone)]
pub struct Client {
	tx: mpsc::Sender<actor::AuthActorMessage>,
}

impl Client {
	/// Creates a new auth client.
	/// `auth_url` is the base URL path to the cvmauth server to use.
	/// `secret_key` is the given secret key for said server.
	///
	/// # Example
	/// ```rust
	/// use cvm12_rs::auth;
	///
	/// async fn my_auth() {
	///     let client = auth::Client::new("https://cvmauth.mycvm.xyz".into(), "SECRET_KEY_UNSAFE".into());
	/// }
	/// ```
	pub fn new(auth_url: String, secret_key: String) -> Self {
		Self {
			tx: actor::AuthActor::spawn_actor(auth_url, secret_key),
		}
	}

	/// Shuts down the auth client. Once done this client will no longer be usable.
	pub async fn shutdown(&self) {
		let _ = self.tx.send(actor::AuthActorMessage::Shutdown).await;
	}

    /// Authenticates a user.
	pub async fn authenticate(
		&self,
		token: String,
		ip: String,
	) -> result::Result<types::AuthJoinResponse> {
		let (tx, rx) = oneshot::channel();

		let _ = self
			.tx
			.send(actor::AuthActorMessage::Authenticate {
				session_token: token,
				ip: ip,
				tx: tx,
			})
			.await;

		match rx.await {
			Ok(res) => Ok(res),
			// See above FIXME
			Err(_err) => Err(result::Error::GeneralFail),
		}
	}
}
