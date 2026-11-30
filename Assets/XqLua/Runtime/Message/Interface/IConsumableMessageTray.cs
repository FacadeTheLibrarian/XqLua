namespace XqLua.Message {
    public interface IConsumableMessageTray<T> : IMessageTray<T> {
        public bool TryConsumeMessage(out T message);
    }
}
