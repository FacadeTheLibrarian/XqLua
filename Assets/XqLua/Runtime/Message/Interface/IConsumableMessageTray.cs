namespace XqLua.Message {
    public interface IConsumableMessageTray<T> : IMessageTray<T> where T : class {
        public bool TryConsumeMessage(out T message);
    }
}
