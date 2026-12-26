//! Low-level IO routines

use tokio::io::{AsyncBufReadExt, AsyncReadExt, AsyncWriteExt, BufStream};

use super::result;

/// Reads a single QMP delimited line.
pub async fn read_qmp_line<S>(stream: &mut BufStream<S>) -> result::Result<String>
where
	S: AsyncReadExt + AsyncWriteExt + Unpin + Send,
{
	let mut buf = String::new();
	let n = stream.read_line(&mut buf).await?;

	// should probably actually disconnect
	if n == 0 {
		return Err(result::QmpError::IoError(std::io::Error::from(
			std::io::ErrorKind::UnexpectedEof,
		)));
	}

	Ok(buf)
}

pub async fn write_qmp_line<S>(
	stream: &mut BufStream<S>,
	string: &String,
) -> result::Result<()>
where
	S: AsyncReadExt + AsyncWriteExt + Unpin + Send,
{
    // rough but whatever
	let delimited = format!("{}\r\n", string);

	stream.write_all(delimited.as_bytes()).await?;

    // FIXME: We probably shouldn't do this all the time but I mean
    // QMP isn't that high bandwidth so it's probably fine.
	stream.flush().await?;
	
	Ok(())
}