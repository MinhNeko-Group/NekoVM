# Docs

# API Endpoints
- ``api/v0/vms`` - returns a list of VMs
- ``api/v0/screenshot/{vm_name}`` - gets current screenshot of the VM, will be limited to every 30s to prevent abuse

# Commandline Arguments
- ``DEBUG_MODE=1`` (or ``DEBUG_MODE=true``) - runs CollabVM 95 in Debug Mode. Allows for spoofing auth and a couple other bad things you wouldn't want open to the public so make sure NOT to do that.