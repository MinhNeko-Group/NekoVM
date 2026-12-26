# Request for Comment: CollabVM Authentication v2 - Preliminary Writeup

This is a draft detailing the structure of the CollabVM v2 Authentication server and protocol. The intent is to provide a structure that is both simple and easy to get out the door with our limited dev capabilities, but also flexible and easy to extend later on without major refactoring.

While designed specifically for CollabVM's usecase, the auth server, its API, and RPC protocol is meant to be server-agnostic, meaning it will work fine with both the CollabVM Typescript Server (with modification) and the future CollabVM 3, with minimal changes to the auth server itself.

The overall goal is to create an authentication system that is maintainable, practical to implement, easy to extend, and will not hold back future development

This is by no means a final plan and I appreciate and encourage any comments or suggestions. All of this is subject to change

## Backend Design

This section details the basic structure of the server and its protocols, as well as the baseline functionality that is needed before it can be put into production and replace the current authentication server.

### Auth Server Framework

I have chosen .NET Core LTS (C#) with AOT compilation, and ASP.NET Core Identity as the framework for the authentication server. I believe this provides a good balance between performance and feasability. C# is an easy language to learn, and all of the core development team to my knowledge has a working understanding of it. ASP.NET Core Identity is a well supported, mature framework that provides all of the functionality you need for a fully working authentication server out of the box, while also being heavily customizable to fit our exact needs.

### API

- The API for the authentication server is REST-based and object oriented. `GET`, `PUT`, `PATCH`, and `DELETE` verbs are used appropriately.
- This way, user-facing endpoints can be reused for staff usage. The same `PATCH` call by a user to change their account information can be used by an admin to change the information of another user.
- Users authenticate their API calls using a cookie, which has SameSite=Strict and HttpOnly set to prevent token stealing. Core Identity has built in cookie authentication.
- Bots authenticate by providing their bearer token in the `Authorization` header.
- All endpoints should have strict CORS only permitting the auth server's hostname, with two exceptions:
    - The information endpoint, which the CollabVM webapp uses to determine if the user is logged in and retreive the username, should also permit CORS origins that are allowed by any client (VM).
    - The endpoint used to authenticate to a client (VM) should permit CORS origins that are allowed by that client.

### Database

- ASP.NET Core Identity is built to work with Entity Framework Core, which is a mature ORM that can accomplish all of our needs.
- The auth server uses MariaDB as its officially supported database provider. It is commonly used, very easy to install and set up, and our usecase does not require a more complicated solution.

### Users

- Internally, users are exclusively referenced by their immutable ID and not by username. This is common sense and already how Identity Core works out of the box.
- Usernames are stored in a SEPARATE database table from account information. This table can then be shared with bots to prevent unnecessary database lookups and prevent duplicate usernames due to potential bugs. This can also be used to implement aliases in the future quite trivially. User->Username is a HasMany.WithOne relationship.
- Usernames have some restrictions to prevent them from being absurd, but these do not necessarily need to be as strict as the CollabVM 1.x requirements.
- Passwords are stored in Argon2id to allow a clean and simple transition from the old database. Identity uses bcrypt by default, but it is trivial to add a custom provider for Argon2id.
- Users cannot change their username more than once in a configurable period of time.
- Account deletion is self-serve to comply with privacy regulations. A delay can be implemented to prevent users immediately deleting their account to destroy evidence of abuse.

### Clients

- A "Client" here refers to one or more CollabVM servers that are part of the same VM network (e.g. Main CollabVM VMs, ForkieVM, CoolVM, etc).
- A Client can be created by a staff member with the requisite permission, who can then assign it an owner. An owner has full control over their clients.
- Clients all share the central User database, but have their own roles and permissions.
- A Client has a Client ID and a Client Secret. Only the owner has access to the Client Secret.
- Each client has a list of allowed origin hostnames settable by the owner. 

### Roles

- Roles completely replace the old system of ranks.
- A user can have multiple roles.
- Roles are stored in the database and can be created, edited, and deleted at runtime.
- Roles are ordered. Users can only create and edit roles that are ordered below their highest role. Staff cannot perform moderation actions on users with a higher ordered role than them, even if they otherwise have the permission.
    - None of the above restrictions apply if the user has the system administrator bit set.
- Roles exist at two levels: global, and client.
- There are two default roles. They exist by default at both levels and cannot be deleted, or reordered, but their permissions can be changed:
    - Unregistered: Guest users who are not logged into an account.
    - Registered: Implicitly assigned to all registered users.
- Only a system administrator, or a user with the permission, can create and assign global roles.
- The owner of a client, and anyone they delegate the permission to, can create and assign client roles.
- A role consists of an immutable ID, a name, a set of permissions, and metadata.
    - Metadata consists of a description and a color. More can be added if and when needed.
    - Clients should color usernames by each user's highest colored role.
    - LATER: Role badges

### Permissions

- Permissions are assigned to roles only. User overrides do not exist.
- The above rule has the sole exception of the system administrator bit, which is set directly on a user and gives them FULL control over the authentication server including all permissions. Only another system administrator can set or remove this bit. The first account created on the server is a system administrator, unless configured otherwise.
- Permissions consist of an immutable string scope and an immutable string ID.
- There are three scopes in the default implementation: `system`, `client`, and `vm`. These are explained below, along with examples that are subject to change.
- System permissions: Apply to the entire authentication server. Can only be applied to global roles.
    - `system.bots`: Create bots. Assign any role the actor possesses to their bots.
    - `system.manage_clients`: Create and delete clients, assign owners, and has full access to the roles and permissions of all clients.
    - `system.enum_users`: Enumerate and search all users and bots, their account metadata, and their roles.
    - `system.edit_users`: Change the username, email, and password of a user (except one with a higher ordered role). Edit the username of a bot, and forcibly regenerate its token.
    - `system.manage_roles`: Create, edit, and reorder global roles below the actor's highest ordered role. Can assign any permissions that the actor themself possesses. Can assign or revoke any role lower than the actor's highest ordered role to any user except one with a higher ordered role.
    - `system.ban`: Globally ban a user and/or IP addresses, and view all bans.
- Client permissions: Auth-related permissions that apply to individual clients. If applied to a global role, any user with the role will have these permissions in ALL clients.
    - `client.manage_roles`: Create, edit, and reorder client roles below the actor's highest ordered role. Can assign any permissions that the actor themself possesses. Can assign or revoke any role lower than the actor's highest ordered role to any user except one with a higher ordered role. If assigned to a global role, the actor can edit any role and assign any permission to all clients.
    - `client.ban`: Ban a user and/or IP addresses from the client, and view all client bans.
- VM permissions: Permissions that apply to the CollabVM instance itself. These do not matter to the auth server, but it comes with a default list of them anyway. These apply to individual clients, or all clients if assigned to a global role.
    - `vm.chat`: Send chat messages (initially enabled for default role)
    - `vm.turn`: Take turns (initially enabled for default role)
    - `vm.vote`: Start and participate in votes.
    - `vm.bypass_ratelimit`: Bypass chat rate limit.
    - `vm.restore`: Restore the VM to its initial state.
    - `vm.reboot`: Reboot the VM.
    - `vm.force_vote`: Forcibly pass or cancel a vote.
    - `vm.mute`: Mute a user, preventing them from chatting or controlling the VM.
    - `vm.kick`: Disconnect a user from the VM without banning
    - `vm.manage_turns`: Bypass or clear the turn queue, cancel other users' turns, take indefinite turns, and lock or unlock the turn queue for users without this permission.
    - `vm.user_info`: Get the remote IP address, connection headers, user ID, and possibly other metadata about a user.
    - `vm.raw_msg`: Send raw (unsanitized) chat messages.
    - `vm.hide_screen`: Hide or unhide the screen for users without this permission.
    - `vm.virt_admin`: Perform administrative actions on the underlying virtualization software.
        - What this actually entails depends on which VM controller is in use. For QEMU, gives access to the QEMU monitor.

### Bots

- Bots can be created by any user with the `system.bots` permission. They exist globally.
- A bot can make any API call it has permissions for, as well as join a VM.
- Bot usernames can be changed by the owner.

## Authentication Webapp

- The authentication server uses one unified webapp for login/registration, account management, and system/client administration. I recommend Vue and Tailwind CSS for the framework.
- The CollabVM webapp no longer has any authentication UI (for now) other than the account dropdown. The user is instead directed to the auth webapp.
- The auth webapp should only show pages that the user has access to with their current role set.
- UI controls should be abstracted from the html files. This allows, for example, the full webapp to use the same login/registration UI controls and logic as a separate, standalone html page used to login and then return to the CollabVM webapp.

## CollabVM Webapp Integration

- As with the current auth implementation, the CollabVM webapp supports hot-switching auth servers. Webapps may have a default auth server that is used on the VM list, or none. When a VM is selected, the auth server should be switched to the one provided by the VM, or removed if the VM does not use auth. When the list is returned to, the webapp reloads its default configuration.
- Login, registration, and account management should redirect to the auth webapp, which then redirects back if applicable. A popup window may be used.
    - In the future, a unified webapp for both CollabVM and authentication could be created. This should still provide separate html pages for login and registration so that UserVMs can use central auth from their own webapps (which will still use redirection to the central webapp).

## CollabVM Node RPC

- The CollabVM node maintains a WebSocket connection with the authentication server at all times, the protocol of which is built off of an RPC framework. gRPC is a good option for this. 
- The authentication server provides the node with a list of all global and applicable client roles, and their permissions. It resends this list any time the role table is updated globally or for the applicable client.
- On a set interval (no more than a minute), the CollabVM node makes an RPC call providing the Connection ID, User ID, username, and IP address of every user connected. The auth server then notifies the node if any of the following is true:
    - A user or IP in the list should be disconnected. This happens if the user has been banned, changed their password, or invalidated their session tokens.
    - A user has changed their username/alias.
    - A user has had roles assigned or revoked.
- When ANY user joins (authenticated or not), the node makes an RPC call to check if their IP address has an active ban, and disconnects them if so. The CollabVM server does not create or track bans at all when authentication is enabled.

## VM Authentication Flow

When a user wants to authenticate to a VM, this general flow is followed.

1. The CollabVM node provides its authentication server URI and client ID to the user agent. This should happen at the beginning of the connection.
2. If the provided authentication server is not currently loaded, the user agent should reinitialize its authentication module to the provided server. 
3. The user agent uses the authentication server API to check if it is currently signed in. If not, join the VM as a guest and do not continue until the user signs into their account.
4. When signed in, the user agent makes an API call to the authentication server, providing the Client ID and hostname of the node. If these are satisfactory, the authentication server issues a one-time token for the connection.
    - If the user is banned, the authentication server informs the user of this. The user agent should then close the connection if it was already open.
    - If the hostname is not allowed for the specified client ID, the authentication server should return an error that causes the user agent to immediately abort the connection to the node. An audit log entry should be created as this is a possible attempt at CSRF.
5. If successful, the user agent provides the issued token to the node.
6. The node validates this token via RPC. The authentication server provides the User ID, username/alias, and roles.
7. The node notifies the user agent of successful login and the connection can proceed.

## CollabVM 1.x Integration

I would estimate that to integrate with this new auth server, the TypeScript server would require medium refactoring.

- A new capability can be introduced to the protocol to utilize the new auth system.
- User Agents which support this capability can use the new authentication flow, roles, and permissions natively.
    - Preferably, the webapp should hide or disable any functionality that the user does not have permission for (chat, turns)
    - MAYBE: Represent all users by their user/connection ID rather than username. Would require significantly more refactoring in the protocol and webapp but make things more maintainable overall.
- If authentication is disabled, the server simply does not enable the auth capability and uses staff passwords and ranks the old way.
- Protocol backwards compatibility should be relatively simple:
    - System administrators are represented as Admins, all other roles as Mods, and the default role as Registered
    - Permissions can be converted to the old bitwise format easily, although some will be omitted
    - The old `4.auth` opcode should never be used, as this protocol is completely incompatible with the v1 Auth API. The Registered rank may still be sent to outdated user agents, however.