namespace XqLua.Message {
    public interface IMessageTray<T> {
        public IPublisher<T> OnMessageArrived { get; }
        public bool TryReadMessage(out T message);
    }
}
