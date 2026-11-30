using System;

namespace XqLua.Message {
    /// <summary>
    /// 通常のPublisherに加え、メッセージを保持して取り逃した発火もカバーできる機能を提供するクラス
    /// </summary>
    /// <typeparam name="T">メッセージの型 参照型</typeparam>
    public sealed class MessageTray<T> : IMessageTray<T>, IConsumableMessageTray<T>, IDisposable where T : class {
        /// <summary>
        /// メッセージが届いたときに発火する
        /// </summary>
        public IPublisher<T> OnMessageArrived => _onMessageArrived;
        private Publisher<T> _onMessageArrived = default;

        /// <summary>
        /// メッセージの実体
        /// </summary>
        private T _onTray = null;

        /// <summary>
        /// 点ではなく線でイベントを管理するMessageTrayを生成する
        /// </summary>
        public MessageTray() {
            _onMessageArrived = new Publisher<T>();
        }

        /// <summary>
        /// リソースの破棄
        /// </summary>
        public void Dispose() {
            _onMessageArrived.Dispose();
        }

        /// <summary>
        /// メッセージを読み取る
        /// 値はそのまま残る
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <returns>メッセージが存在するか</returns>
        public bool TryReadMessage(out T message) {
            if (_onTray != null) {
                message = _onTray;
                return true;
            }
            message = null;
            return false;
        }

        /// <summary>
        /// メッセージを読み取る
        /// 値を消費して、次のメッセージまで読み取れなくする
        /// </summary>
        /// <param name="message">メッセージ</param>
        /// <returns>メッセージが存在するか</returns>
        public bool TryConsumeMessage(out T message) {
            if (_onTray != null) {
                message = _onTray;
                _onTray = null;
                return true;
            }
            message = null;
            return false;
        }

        /// <summary>
        /// メッセージを登録する
        /// </summary>
        /// <param name="message">登録するメッセージ</param>
        /// <exception cref="ArgumentNullException">メッセージにnullが渡された場合スロー</exception>
        public void PutMessage(T message) {
            if(message == null) {
                throw new ArgumentNullException(nameof(message));
            }
            _onTray = message;
            _onMessageArrived.Invoke(message);
        }

        /// <summary>
        /// メッセージを削除する
        /// 削除の際にはPutMessageでnullを渡すのではなくこちらを呼んでください
        /// </summary>
        public void EraseMessage() {
            _onTray = null;
        }
    }
}