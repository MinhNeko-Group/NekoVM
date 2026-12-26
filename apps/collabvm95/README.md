# CollabVM 95
The next generation of CollabVM Technology. Currently in development and is in a pre-alpha (i.e. unsuitable for production use).

# What do I need to run it?
- [.NET Core 10.0 SDK](https://learn.microsoft.com/en-us/dotnet/core/install/)
- Node.JS with corepack enabled
- libopus
- Install webapp dependencies: `cd webapp && yarn`

# How do I run it?
- Open a terminal (this currently is only tested on and only supports Linux)
- `COLLABVM_DEV_AUTH=1 dotnet run --project Computernewb.CollabVM.Server`
- in another terminal: `dotnet run --project Computernewb.CollabVM.NodeWorker --vm-id vm1`
- in ANOTHER terminal: `cd webapp && yarn dev` (or run `npm run dev -- -- host` if you want changes to the webapp to show live)
- Visit https://127.0.0.1:5173/ in your browser and it should work hopefully

# TODO
- Most of the stuff is "done", but in a gross prototype state. So pretty much make it NOT a prototype and actually make it stable. After that, lots and lots of testing.
- Actual auth needs to be added