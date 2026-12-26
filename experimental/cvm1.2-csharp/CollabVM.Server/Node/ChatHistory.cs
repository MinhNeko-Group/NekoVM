using CircularBuffer;
using CollabVM.Server.Types;

namespace CollabVM.Server.Node;

public class ChatHistory {
    private readonly int _length;
    private readonly CircularBuffer<CollabVMChatMessage> _buffer;
    public ChatHistory(int length) {
        _length = length;
        _buffer = new CircularBuffer<CollabVMChatMessage>(length);
    }

    public void Push(CollabVMChatMessage message) {
        _buffer.PushBack(message);
    }

    public CollabVMChatMessage[] ToArray() {
        return _buffer.ToArray();
    }
}