using System;

namespace XqLua {
    /// <summary>
    /// 監視する値の変更をIPublisherを通して通知するインターフェース
    /// </summary>
    /// <typeparam name="T">監視する値の型</typeparam>
    public interface IReactiveProperty<T> : IPublisher<T> {
        /// <summary>
        /// 監視している値の現在の値
        /// </summary>
        public T Value { get; }

        /// <summary>
        /// 初期値を無視する購読
        /// ReactiveProperty.Skip(1).Subscribe()と同じ挙動
        /// </summary>
        /// <param name="subscriber">呼び出してほしいメソッド</param>
        /// <returns>購読の解除を担当するDisposableSubscription</returns>
        public IDisposableSubscription SilentSubscribe(Action<T> subscriber);
    }
}