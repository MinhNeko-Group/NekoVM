//! user-related types

use serde_repr::*;

#[derive(Serialize_repr, Deserialize_repr, Debug)]
#[repr(u16)]
pub enum Rank {
    Unregistered = 0,
    Registered,
    Admin,
    Moderator
}