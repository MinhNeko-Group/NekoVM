use thiserror::Error;

/// QMP library error.
/// FIXME: more arms
#[derive(Error, Debug)]
pub enum Error {
	#[error(transparent)]
	IoError(#[from] tokio::io::Error),

	#[error(transparent)]
	HttpError(#[from] reqwest::Error),

	#[error(transparent)]
	JsonError(#[from] serde_json::Error),

    #[error("general failure")]
    GeneralFail,
}

pub type Result<T> = std::result::Result<T, Error>;