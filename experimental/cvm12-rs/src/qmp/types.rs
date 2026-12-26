//! Strong typed QMP messages (For the most part)...
use serde::{Deserialize, Serialize};

#[derive(Deserialize, Debug)]
pub struct QmpHandshakeSemVer {
	pub major: i32,
	pub minor: i32,
	pub micro: i32,
}

#[derive(Deserialize, Debug)]
pub struct QmpHandshakeQMPVersion {
	pub qemu: QmpHandshakeSemVer,
	pub package: String,
}

/// "QMP" object
#[derive(Deserialize, Debug)]
pub struct QmpHandshakeQMP {
	pub version: QmpHandshakeQMPVersion,
	pub capabilities: Vec<String>,
}

#[derive(Deserialize, Debug)]
pub struct QmpHandshake {
	#[serde(rename = "QMP")]
	pub qmp: QmpHandshakeQMP,
}

#[derive(Serialize, Debug)]
pub struct QmpExecute {
	pub execute: String,

	/// Really, this is defined in the QMP as *any* JSON value,
	/// but we only use a u32 here.
	pub id: u32,

	#[serde(skip_serializing_if = "Option::is_none")]
	pub arguments: Option<serde_json::Value>
}