use crate::user_types::Rank;
use serde::{Deserialize, Serialize};

#[derive(Serialize, Deserialize, Debug)]
pub struct AuthJoinBody {
	#[serde(rename = "secretKey")]
	pub secret_key: String,

	#[serde(rename = "sessionToken")]
	pub session_token: String,

	pub ip: String,
}

#[derive(Deserialize, Debug)]
pub struct AuthJoinResponse {
	pub success: bool,
	#[serde(rename = "clientSuccess")]
	pub client_sucess: bool,
	pub username: Option<String>,
	pub error: Option<String>,
	pub rank: Rank,

	pub banned: Option<bool>,
	#[serde(rename = "banReason")]
	pub ban_reason: Option<String>
}
