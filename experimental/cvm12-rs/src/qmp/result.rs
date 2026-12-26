use thiserror::Error;

/// QMP library error.
/// FIXME: more arms
#[derive(Error, Debug)]
pub enum QmpError {
	#[error(transparent)]
	IoError(#[from] tokio::io::Error),

	#[error(transparent)]
	JsonError(#[from] serde_json::Error),

	#[error("invalid state for operation")]
	InvalidState,

    #[error("general failure")]
    GeneralFail,
}

pub type Result<T> = std::result::Result<T, QmpError>;