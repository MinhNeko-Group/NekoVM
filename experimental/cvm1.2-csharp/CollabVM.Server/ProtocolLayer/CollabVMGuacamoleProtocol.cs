using System.Collections.ObjectModel;
using System.Net;
using CollabVM.Server.Connection;
using CollabVM.Server.Exceptions;
using CollabVM.Server.Types;
using Microsoft.Extensions.Logging;

namespace CollabVM.Server.ProtocolLayer;

public class CollabVMGuacamoleProtocol : ICollabVMProtocol {
    public string WebSocketSubProtocol => "guacamole";
    private readonly ILogger<CollabVMGuacamoleProtocol> _logger;
    private readonly IProtocolMessageHandler _messageHandler;
    public CollabVMGuacamoleProtocol(ILogger<CollabVMGuacamoleProtocol> logger, IProtocolMessageHandler messageHandler) {
        _logger = logger;
        _messageHandler = messageHandler;
    }

    public Task HandleBinaryAsync(CollabVMClientConnection client, Memory<byte> data, CancellationToken ct = default) {
        // Client should not be sending any binary data
        return client.CloseAsync(ct);
    }

    public async Task HandleTextAsync(CollabVMClientConnection client, string data, CancellationToken ct = default) {
        // Decode guacamole instruction
        ReadOnlyCollection<string> instruction;
        try {
            instruction = GuacamoleInstruction.Decode(data);
        }
        catch (GuacamoleException) {
            _logger.LogInformation("Disconnecting connection from {ip} due to invalid guacamole instruction.", client.NetworkLayer.RemoteIPAddress);
            await client.CloseAsync(ct);
            return;
        }
        _logger.LogDebug("Client: {instr}", instruction);
        client.NopTimeout.MessageReceived();
        // The first element is the opcode
        switch (instruction[0]) {
            case "nop": { // No-op (keepalive)
                    await _messageHandler.OnNop(client, ct);
                    break;
                }
            case "cap": { // Capability negotiation

                    break;
                }
            case "login": { // Token authentication

                    break;
                }
            case "noflag": { // Disable geoip broadcast

                    break;
                }
            case "list": { // List VMs
                    await _messageHandler.OnList(client, ct);
                    break;
                }
            case "connect": { // Connect to VM
                    if (instruction.Count != 2) {
                        return;
                    }

                    await _messageHandler.OnConnect(client, instruction[1], ct);
                    break;
                }
            case "view": { // View-only mode

                    break;
                }
            case "rename": { // Rename
                    var username = instruction.Count > 1 ? instruction[1] : null;
                    
                    await _messageHandler.OnRename(client, username, ct);
                    break;
                }
            case "chat": { // Send chat message
                    if (instruction.Count != 2) {
                        return;
                    }

                    await _messageHandler.OnChat(client, instruction[1], ct);
                    break;
                }
            case "turn": { // Take or drop turn

                    break;
                }
            case "mouse": { // Mouse input

                    break;
                }
            case "key": { // Keyboard input

                    break;
                }
            case "vote": { // Vote for reset

                    break;
                }
            case "admin": { // Admin operations
                    await HandleAdminInstruction(client, instruction, ct);
                    break;
                }
            default: {
                    _logger.LogDebug("Unknown guacamole op-code {op}", instruction[0]);
                    break;
                }
        }
    }
    private async Task HandleAdminInstruction(CollabVMClientConnection client, ReadOnlyCollection<string> instruction, CancellationToken ct = default) {
        // Second element is admin sub-opcode
        switch (instruction[1]) {
            case "2": { // Staff password login

                    break;
                }
            case "5": { // VM monitor

                    break;
                }
            case "8": { // Restore VM

                    break;
                }
            case "10": { // Reboot VM

                    break;
                }
            case "12": { // Ban user

                    break;
                }
            case "13": { // Force end vote

                    break;
                }
            case "14": { // Mute user

                    break;
                }
            case "15": { // Kick user

                    break;
                }
            case "16": { // End turn

                    break;
                }
            case "17": { // Clear turn queue

                    break;
                }
            case "18": { // Rename user

                    break;
                }
            case "19": { // Get IP

                    break;
                }
            case "20": { // Bypass turn queue

                    break;
                }
            case "21": { // Send raw message

                    break;
                }
            case "22": { // Enable/disable turn queue

                    break;
                }
            case "23": { // Indefinite turn

                    break;
                }
            case "24": { // Hide/Unhide Screen

                    break;
                }
            case "25": { // Send system message

                    break;
                }
        }
    }

    public async Task SendInstruction(CollabVMClientConnection client, string[] instruction, CancellationToken ct = default) {
        var instructionEncoded = GuacamoleInstruction.Encode(instruction);
        await client.NetworkLayer.SendTextAsync(instructionEncoded, ct);
    }

    public Task SendNop(CollabVMClientConnection client, CancellationToken ct = default) {
        return SendInstruction(client, ["nop"], ct);
    }

    public async Task SendList(CollabVMClientConnection client, CollabVMListNode[] list, CancellationToken ct = default) {
        List<string> instr = ["list"];

        foreach (var node in list) {
            instr.Add(node.Id);
            instr.Add(node.DisplayName);
            instr.Add(Convert.ToBase64String(node.Thumbnail));
        }

        await SendInstruction(client, [.. instr], ct);
    }

    public async Task SendClientRenamed(CollabVMClientConnection client, string username, CollabVMRenameStatus status, CancellationToken ct = default) {
        await SendInstruction(client, ["rename", "0", ((int) status).ToString(), username], ct);
    }

    public async Task SendConnectOKResponse(CollabVMClientConnection client, bool hasVotes, CancellationToken ct = default) {
        await SendInstruction(client, ["connect", "1", "1", hasVotes ? "1" : "0", "0"], ct);
    }

    public async Task SendConnectFailResponse(CollabVMClientConnection client, CancellationToken ct = default) {
        await SendInstruction(client, ["connect", "0"], ct);
    }

    public async Task SendSystemMessage(CollabVMClientConnection client, string message, CancellationToken ct = default) {
        await SendInstruction(client, ["chat", "", message], ct);
    }

    public async Task SendChatMessage(CollabVMClientConnection client, CollabVMChatMessage message, CancellationToken ct = default) {
        await SendInstruction(client, ["chat", message.Username, WebUtility.HtmlEncode(message.Message)], ct);
    }

    public async Task SendAddUser(CollabVMClientConnection client, CollabVMUserData[] users, CancellationToken ct = default) {
        List<string> instr = ["adduser", users.Length.ToString()];

        foreach (var user in users) {
            instr.AddRange([user.Username, ((int) user.Rank).ToString()]);
        }

        await SendInstruction(client, [ ..instr], ct);
    }

    public async Task SendRemoveUser(CollabVMClientConnection client, string username, CancellationToken ct = default) {
        await SendInstruction(client, ["remuser", "1", username], ct);
    }

    public async Task SendChatHistory(CollabVMClientConnection client, CollabVMChatMessage[] history, CancellationToken ct = default) {
        List<string> instr = ["chat"];

        foreach (var msg in history) {
            instr.Add(msg.Username);
            instr.Add(msg.Message);
        }

        await SendInstruction(client, [ ..instr], ct);
    }

    public async Task SendUserRenamed(CollabVMClientConnection client, string oldUsername, string newUsername, CancellationToken ct = default) {
        await SendInstruction(client, ["rename", "1", oldUsername, newUsername], ct);
    }
}
