# XqLua
### エクスクルーア 
**C# eventのラップ**と、**簡略・単純化したUniRx/R3の機能**を提供する**Unity/C#用ライブラリ**です。

## 目次
1. [特徴](#feature)
2. [サンプルコード](#samples)
   - [Unityサンプル](#unity-samples)   
3. [導入](#installation)
4. [概要](#overview)
   - [思想](#how-its-made)
   - [プロジェクト対象](#projects)
5. [基本機能](#basics)
6. [その他](#miscs)
7. [FAQ](#faq)
8. [ライセンス](#lisense)
9. [更新](#updates)

<a id="feature"></a>
## 特徴
- **C# eventをベースにUniRxに準拠したAPI**
- **StreamやScheduler、非同期など複雑な機能を廃して基本的な機能のみを集約**

<a id="samples"></a>
## サンプルコード

---

<a id="unity-samples"></a>
#### Unityを用いたサンプルを用意しています。   
[詳しくはこちらをご覧ください。](/Assets/Sample/README_SAMPLE.md)

---

基本的な構文のサンプルは以下の通りです。
```csharp
    public IPublisher<int> OnDamage => _onDamage;

    private Publisher<int> _onDamage = default;
    private bool _isInvincible = false;

    private IDisposableSubscription _subscription = default;

    private void Start() {
        _onDamage = new Publisher<int>();

        _subscription = OnDamage
            .OnCondition(() => !_isInvincible)
            .Subscribe(value => {
                Debug.Log(value);
            });
    }

    private void OnDestroy() {
        _subscription.Dispose();
        _onDamage.Dispose();
    }

    private void Damage(int value) {
        _onDamage.Invoke(value);
    }
```
#### Publisher
1. eventの代わりに **Publisher\<T>** を生成する
2. 生成した **Publisher\<T>** を、 **IPublisher\<T>** として公開する
3. **IPublisher\<T>** に対して **Subscribe()** をして購読する
4. Subscribeの戻り値を **Dispose()** するか、**AddTo(_disposable)** のようにして **Disposables** に追加、そのDisposablesを **Dispose()** して購読解除
   
---


```csharp
    public IReactiveProperty<int> Hp => _hp;

    private ReactiveProperty<int> _hp = default;
    private Disposables _disposables = default;

    private void Start() {
        _disposables = new Disposables();
        _hp = new ReactiveProperty<int>(100).AddTo(_disposables);

        Hp.OnValueChanged
            .Subscribe(value => Debug.Log(value))
            .AddTo(_disposables);
    }

    private void OnDestroy() {
        _disposables.Dispose();
    }

    private void Damage(int value) {
        _hp.Value - value;
    }
    
    private void Heal(int value) {
        int minimum = Mathf.Min(100, _hp.Value + value);
        _hp.SetForceNotify(minimum);
    }
```

#### ReactiveProperty
1. **ReactiveProperty\<T>** を生成する<br>同時に初期値も設定可能
2. 生成した **ReactiveProperty\<T>** を **IReactiveProperty\<T>** として公開する
3. 購読、購読解除は **Publisher\<T> と同様**
4. 
    | アクセサ/メソッド | 効果 |
    | --- | --- |
    | **.Value** | 値が現在と違えば発火 |
    | **.SetForceNotify()** | どんな値でも強制発火 |
    | **.SetWithoutNotify()** | どんな値でも発火しない |

    のいずれかで値を変更する

#### Disposables
1. **Disposables** を生成する
2. **Subscribe() の戻り値**である **IDisposableSubscription** を **Add** して登録する<br>もしくは **IDisposableSubscription** に対して **.AddTo(_disposables)** のように記述して登録する
3. **OnDestroy()** や **IDisposable.Dispose()** において **Dispose()** する
<a id="installation"></a>
## 導入

### Package Managerを使う場合
1. Window ->  Package Manager から Package Manager を開く
2. 「+」ボタン ->  Add package from git URL を選択
3. 以下を入力してインストール  
    * https://github.com/FacadeTheLibrarian/XqLua.git?path=/Assets/XqLua
---
### スクリプトを直接入れる場合
1. RuntimeフォルダをそのままUnityプロジェクトでお使いのスクリプトフォルダに入れてください

<a id="overview"></a>
## 概要
**UniRxの(R)3歩前に使うライブラリ**をテーマに、**eventとUniRx/R3の中間、橋渡し**といった位置付けで、教育/学習目的として制作しています。  

> C# eventを使っていて購読解除のはん雑さや、参照の追いにくさという痛みを感じている。    
> かといってUniRx/R3に手を出すにはまだ早い気がするし、機能が多すぎて手に余る...。

といった方のためのライブラリです。   

---
<a id="how-its-made"></a>
#### 思想
C#のeventは「**購読したら購読解除**」がワンセットになっていますが、例えばこのように
```csharp
[SerializeField] private MyPublisher _publisher = default;

private void Start() {
    _publisher.OnEvent += DoSomething;
}

private void OnDestroy() {
    _publisher.OnEvent -= DoSomething;
}

private void DoSomething() { }
```
**同じような式を書かなくてはならず**、また **+** と **-** を**取り違えやすい**、そもそも**購読解除自体を忘れがち**...ということもあります。     
また、購読が増えてくると**誰が何を購読しているか管理がとても難しく**なります。     

eventは基本的に
```csharp
public event Action OnEvent = delegate { }
```
という風に記述しますが、Visual StudioのIntelliSenseにおいて「**n件の参照**」といった形で**誰から参照されているのかを見ることができません**。　　

※ Visual Studio 2026 のアップデートで参照が見えるようになりました！
このライブラリの存在意義が危うくなりましたが、eventの購読と購読解除が面倒という点は変わりません。

そこで、
```csharp
private Publisher<int> _publisher = default;
private IDisposableSubscription _subscription = default;

private void Start() {
    _publisher = new Publisher<int>();
    _subscription = _publisher.Subscribe(DoSomeThing);
}

private void OnDestroy() {
    _subscription.Dispose();
}

private void DoSomething(int value) { }
```
というラッパを書き、        

- eventの購読と解除を**クラスに抽象化**し、**メソッドを呼ぶことで購読の解除をしよう**。    
- さらにeventを**クラス**(インターフェース)**で公開する**ことでIntelliSenseなどで**参照を追えるようにしよう**。       

というのが基本的な考え方です。      

そこに、UniRx/R3の便利な機能とAPIの方式を一部導入して、**eventとUniRx/R3の中間となるライブラリ**を目指したのが**XqLua**になります。

それならいっそUniRxを使えばいいのでは？と思うかもしれませんが、初学者にとってUniRxやR3は手に余ることが多いです。        
「強そうだから」「LLMがそう言っていたから」使うのではなく、まずはeventから始めて、上述の痛みを感じたところでXqLuaを使って、最終的にUniRxを使い始めてほしいと思います。

---
<a id="projects"></a>
#### プロジェクト対象
**個人開発**や**学生開発**、**ハッカソン**など**小規模開発**には十分に耐えられると思います。      
しかし、それ以上は保証できませんので、**UniRx/R3を勉強して導入**することをおすすめします。    
特に**スレッドをまたいだ処理**に関しては**対応していない**ので、なおさら乗り換えるべきだと思います。

|             | XqLua     | UniRx/R3 |
| ----------- | --------- | -------- |
| eventベース    | ○         | ×        |
| Observable  | ×         | ○        |
| Subject     | Publisher | Subject  |
| Operator    | 最低限       | 豊富で便利    |
| Scheduler   | ×         | ○        |
| 非同期系 | 一部のみ      | 豊富で便利       |
| スレッド間処理 | **非対応** | 対応 |

<a id="basics"></a>
## 基本機能
### Publisher
C#の**event**に相当するクラスです。     
基本的にはUniRx/R3の**Subject**を模しており、**Subscribe()によって購読**、**Invoke()によって発火**することができます。      
**IPublisher\<T>** を公開することで本家と同じく**購読のみ許すプロパティを公開**できます。   

**event Action** (引数がない、タイミングを取るだけのevent)に相当するPublisherを作る場合は、 **Publisher\<Empty>** として生成してください。       
発火するときは **.Invoke(Empty.Default);** で発火できます。      
Void は UniRx の **Unit** に当たります。
**引数が空**なので**Empty**と、直感的になるような名前を採用しています。

購読解除は、Subscribeの戻り値である **IDisposableSubscription** を **Dispose()** することによって解除できます。     
**この購読解除を忘れるとリークします。**        
具体的には、内部のeventに**メソッドが登録されたまま**になってしまい、**予想外のところで発火してしまう**、**メソッドがGCに引っかからない**など**不都合が生じます**。     

忘れないように**Dispose()をクセ付ける**か、後述の**Disposables**を使って**確実に購読解除**しましょう。              
実際にUniRxにおいて初学者のうちは**SubjectやSubscribeのDisposeを忘れがち**なので、XqLuaでもそれに準拠して「**PublisherをnewしたらDisposeする**」「**SubscribeしたらDisposeする**」のサイクルで実装しています。

#### AwaitableSubscription
IPublisher\<T>を**AwaitableSubscribe\<T>** で購読することで、**発火を1回だけ待つことのできるAwaitable\<T>を生成**することができます。  
使用するときは**必ずCancellationTokenを引数に与えて購読してください**。キャンセルができなくなってしまいます。
```csharp
public class PublisherClass : MonoBehaviour {
    public Publisher<int> Publisher => _publisher;
    private Publisher<int> _publisher = default;

    ...
}

public class AwaitClass : MonoBehaviour {
    [SerializeField] private PublisherClass _publisher = default;
    private CancellationTokenSource _source = default;

    public void Start() {
        _source = new CancellationTokenSource();
    }

    public async Awaitable WaitForValue() {
        Awaitable<int> awaitabe = _publisher.Publisher.AwaitableSubscription(_source.Token);
        int value = 0;
        try {
            value = await awaitable;
        }
        catch (Exception exception) {
            ...
        }

        ...
    }
}
```
PublisherClass.Publisherが発火すると、AwaitClass.WaitForValueの "await awaitable" が値を返します。この購読は自動で解除されるので、Disposeする必要はありません。

また、IPublisherは第四引数まで対応しています。タプルで受け取ってください。
```
(int first, float second) value = await awaitable;
```

更新(2026/9/25):  
AwaitableSubscriptionを**AwaitableSubscribe**に名称変更しました。
AwaitableSubscriptionはObsoleteでマークしてあります。使用している場合は変更してください。

---

### EventPublisher
**もともと存在するeventをラップ**するためのクラスです。     
UniRxでは**FromEvent**に相当します。

**EventPublisher.FromEvent\<T>()** を、購読と購読解除のメソッドを引数に与えて呼ぶと **IPublisher\<T>** を生成することができます。

```csharp
public event Action<int> OnEvent = delegate { }

public void Start() {
    _disposables = new Disposables();

    IPublisher<int> eventPublisher = EventPublisher<int>.FromEvent(
        method => OnEvent += method,
        method => OnEvent -= method
    );
}
```

生成した IPublisher\<T> は、前述の**Publisherと同じように購読とOperatorの登録をする**ことができます。

ここで生成したIPublisher\<T>をDisposeする必要はありません。
本家 Observable.FromEvent も Dispose が実装されていないのでそれに準拠してます。

重要なのは、**Subscribeしたときの戻り値であるIDisposableSubscriptionのDispose()を忘れるとリークする**ことですのでそちらには注意してください。

---

### Operator
UniRx/R3の**Operator**を模したクラス群です。    
PublisherかほかのOperatorに続いて**チェーンメソッドを記述**することで、**どんな条件の時にeventの発火を受け取りたいか**を**フィルタリング**することができます。  
短絡評価を実装しており、`Skip(1).Take(1)` としても、Skipが消費されたときTakeは消費されません。

**使用頻度の高そうなOperatorだけ**抽出して実装しています。  
なお、完全に互換性があるわけではなく**あくまで同じような動作をする**、といった位置付けです。

| Operator       | 説明           | 引数 | UniRx/R3 |
| -------------- | ------------ | ------------ | ------------ |
| OnCondition    | 条件を満たした時だけ発火を通す | Func\<bool>| Where|
| OnValueIs      | 流れてきた値が条件を満たした時だけ発火を通す | Func\<T, bool>| Where |
| OnValueChanged | 値が変わった時だけ発火を通す  |なし| Distinct |
| Skip           | 指定回数だけ最初の発火を無視する | int | Skip |
| Take           | 指定回数の分だけ発火を通す | int | Take |
| WithInterval   | 一度発火を通したら指定秒数の間無視する<br>時間の基準は引数によってSystem.DateTime基準(デフォルト)か、Unity.Time基準かを変更可能※ |float, (TimeMode.e_timeMode)| ThrottleFirst |
| WithDelay      | 一定時間後に発火させる |float| Delay|
| ConvertTo      | 値(TPrev)を別の値(TNext)に変換する |Func\<TPrev, TNext>| Select |
| WithDebugLog   | 流れてきた値をログに出力する |なし| Debug(UniRx) |
| WithMessage    | メッセージをログに出力する<br>メッセージ中に { } があると、現在の値に変換される |string| Do(UniRx) |

※System.DateTimeはUnityEngine.Time.timeScaleの影響を受けず、逆にUnity.Timeだと受ける

UniRxユーザやLinqに慣れている方からすると多少違和感のある名前ですが、Select, Where, ThrottleFirstなど一般的には直感的でないと思うので、動作を想像しやすい名前を採用しました。 

なお、BaseOperatorを継承すれば本家のように新しいOperatorを実装することもできます。  

---
### ReactiveProperty
UniRx/R3にも存在する**ReactiveProperty**を簡略化したクラスです。    
機能を「**値を監視し、変更があれば発火する**」だけに絞っています。  
Publisherと同じく、**IReactiveProperty\<T>** を公開することができます。

また、ReactivePropertyを購読したとき、その購読に向けて即座に発火します。  
たとえば
```csharp
_reactiveProperty.Subscribe(value => Debug.Log(value)).AddTo(_disposables);
```
としたとき、**Subscribeを呼んだ時点で`Debug.Log(value)`が実行**されます。

この挙動はUniRxでも同等で、この発火を受け取りたくない場合は`.Skip(1)`のOperatorを付けることで最初の発火を無視することができます。      
なお、`.Skip(1)`の例のように、**Operatorは消費される**ので注意してください。

---
### Disposables
同じくUniRx/R3に存在する**CompositeDisposable**を模したクラスです。 
**IDisposableSubscription**を**Add()**で登録し、**Dispose()** でまとめて**リソースの破棄**、つまり**購読解除**することができます。  

本家と同じように**AddTo()で登録**できる拡張メソッドを用意しています。 

また、内部では**IDisposableを管理**しています。     
そのため、IDisposableを持ったクラスはすべて登録することができ、IDisposableSubscriptionはIDisposableを持っているためもちろん登録できます。   
なおIDisposableSubscriptionは「**購読の戻り値に意味がある**」ことを強調するために特別な実装をしています。

なお、実装は**非同期に対応していません**ので注意してください。

<a id="miscs"></a>
## その他
以下の方法で、起きやすいエラーを日本語で表示するデバッグモードを設定できます。
1. Edit -> Project Settings を開く
2. Player -> Other Settings -> Script Compilation -> Scripting Define Symbols を開く
3. `XQLUA_DEBUG` を追加する

具体的には
- XqLua側でハンドルできるエラーの検知
- Disposeが必要な購読などが行われたときに記録を行い、Dispose漏れがあれば警告
を実装しています。

<a id="faq"></a>
## FAQ
Q. eventとの違いは?     

A.      
購読をクラスで表現しているので**購読解除をDisposeで管理**できます。        
Operatorによって「**どんな条件の時に値を受け取りたいか**」というフィルタリングも可能です。        

Q. UniRxの代わりになりますか?      
A.      
**なりません。**        

**最低限の機能**だけを実装しているので、**不便を感じた場合はUniRx**を勉強してみてください。     
とりすーぷ(toRisouP)さんの資料がおすすめです。

Q. Luaという言語と関係はありますか？        
A.      
**関係ありません。**        
テーマの「UniRxの(R)3歩前に使うライブラリ」というところで
1. UniRxをシーザー暗号で-(R)3すると、XqlUa
2. その単語の区切り(3-2)をR(everse)するとXqLua(2-3)
   
という偶然です。

<a id="lisense"></a>
## ライセンス
公開するので一応MITライセンスをつけています。   
なお、学生さんの場合は使ったことを教えていただけると私がすごく喜びます。

<a id="updates"></a>
## 更新
### 2026/9/11
#### Action<T, U> のeventに対してもFromEventを書けるようになりました。　　
```csharp
public event Action<int, float> TwoParametersEvent = delegate { };

public void Start() {
    Publisher<int, float>.FromEvent(
        handle => TwoParametersEvent += handle,
        handle => TwoParametersEvent -= handle
    );
}
```
ただし、operatorが未実装で使うことができません。必要になったら実装します。
### 2026/9/24
#### IDisposableをGameObjectに対して紐づけできるようになりました。  
```csharp
private Publisher<int> _publisher = default;
private GameObject _gameObject = default;

public void Start() {
    _publisher = new Publisher<int>().AddTo(_gameObject);
    _publisher.Subscribe(value => { Debug.Log(value); }).AddTo(_gameObject);
}
```
としたとき、_gameObjectがDestoryされOnDestoryが呼ばれたとき、_publisherと、それに対する購読のDisposeが呼ばれます。
内部実装はAddToGameObjectにMonoBehaviourを追加し、OnDestroyでDisposablesをDisposeする、という方式です。
### 2026/9/25
#### 2026/9/11の更新で行った複数の引数への対応をAction<T, U, V>とAction<T, U, V, W>まで対応させました。　　
```csharp
public event Action<int, float, bool> ThreeParametersEvent = delegate { };
public event Action<int, float, bool, string> FourParametersEvent = delegate { };

public void Start() {
    Publisher<int, float, bool>.FromEvent(
        handle => ThreeParametersEvent += handle,
        handle => ThreeParametersEvent -= handle
    );
    Publisher<int, float, bool, string>.FromEvent(
        handle => FourParametersEvent += handle,
        handle => FourParametersEvent -= handle
    );
}
```
また、operatorには対応していません。

#### この複数の引数に対応する機能を、AwaitableSubscribeにも適用しました。
```csharp
private Publisher<int, float> _twoParametersPublisher = default;
private CancellationTokenSource _source = default;

public void Start() {
    _twoParametersPublisher = new Publisher<int, float>();
    _source = new CancellationTokenSource();
    Awaitable<(int, float)> awaitabe = _twoParametersPublisher.AwaitableSubscription(_source.Token);
}
```

#### AwaitableSubscribeをReactivePropertyに対しても使えるようになりました。
```csharp
private ReactiveProperty<int> _reactiveProperty = default;
private CancellationTokenSource _source = default;

public void Start() {
    _reactiveProperty = new ReactiveProperty<int>();
    _source = new CancellationTokenSource();
    Awaitable<int> awaitabe = _reactiveProperty.AwaitableSubscription(_source.Token);
}
```

### MessageTrayを追加しました
イベントを購読しても、タイミングによっては発火後に購読してしまい値を取り逃してしまう場合があります。  
そこで発火時に値を保持して購読前に確認できる機能を持ったクラスを追加しました。

```csharp
public class Message {
    ...
}

private MessageTray<Message> _tray = default;

public void Start(){
    _tray = new MessageTray<Message>();

    Message message = new Message();

    _tray.PutMessage(message);

    if(_tray.TryReadMessage(out Message messageOnTray)) {
        ...
    }
}
```

また、MessageTrayはIMessageTrayとして公開でき、AwaitableSubscribeにも対応しています。

```csharp
public class Message {
    ...
}

public IMessageTray<Message> Tray => _tray;
private MessageTray<Message> _tray = default;

private CancellationTokenSource _source = default;

public void Start(){
    _source = new CancellationToken();
    Awaitable<Message> awaitable = Tray.AwaitableSubscribe(_source.Token);
}
```

読んだメッセージは消されず、次にPutMessageでメッセージが更新されるまで残ります。  
また、PublisherのEmpty相当として**BlankMessageのインスタンス**を用意しています。BlankMessage.Defaultで呼び出せます。

### 2026/10/1
#### MonoBehaviourを継承したスクリプトもAddToできるようになりました
2026/9/24更新を拡張してMonoBehaviourを継承したスクリプトを直接AddToできるように機能を追加しました。
```csharp
private Publisher<int> _publisher = default;
private TestMonoBehaviour _monoBehaviour = default;

public void Start() {
    _publisher = new Publisher<int>().AddTo(_gameObject);
    _publisher.Subscribe(value => { Debug.Log(value); }).AddTo(_monoBehaviour);
}

public class TestMonoBehaviour : MonoBehaviour {
    ...
}
```
内部構造はそれほど変わらず、ユーザ側でgameObjectを渡すかライブラリ側でgameObjectを取るかくらいの違いです。

### 2026/10/16
#### UnityEventに対してもFromUnityEventを使って購読できるようになりました
```csharp
public void Start() {
    Publisher<Scene, LoadSceneMode>.FromUnityEvent(
        action => SceneManager.sceneLoaded += action,
        action => SceneManager.sceneLoaded -= action
    ).Subscribe((scene, mode) => {
        UnityEngine.Debug.Log($"Scene loaded: {scene.name}, Mode: {mode}");
    }).AddTo(this);
}
```

### 2026/11/4
#### Slider.OnValueChangedに対しても購読できるようになりました
```csharp
[SerializeField] private Slider _slider = default;

public void Start() {
    _slider.OnValueChangedAsPublisher(value => Debug.Log(value)).AddTo(this);
}
```

### 2026/11/30
#### MessageTrayにメッセージの消費と削除を追加しました
メッセージを読むと同時に次のメッセージまで読めなくするTryConsumeMessageと、メッセージ自体を削除するEraseMessageを追加しました
なお、TryConsumeMessageを公開する場合は、IConsumableMessageTrayとして公開してください
また、IConsumableMessageTrayに対してConsumingAwaitableSubscribeで購読するとメッセージの待機と受け取り時の消費が可能です

#### ReactivePropertyに対して購読をする際、初期値を無視することができるようになりました
```csharp
_reactiveProperty.SilentSubscribe(value => Debug.Log(value)).AddTo(_disposables);
```
ReactivePropertyは、購読時にその購読に対して発火します
ですが、例えばUIの値に対する購読で「値が変更されたとき、スロットマシンのように回転する演出を入れる」とします
このままReactivePropertyで購読してしまうと、購読した瞬間も演出が入ってしまいます
暗幕が開いても演出が出てしまうのはあまりよろしくありません
そこで
```csharp
_reactiveProperty.Skip(1).Subscribe( ... ).AddTo(_disposables);
```
というような解決策が考えられます

それを一行で書けるようにしたのが SilentSubscribe になります

なお、ReactiveProperty専用で、オペレータは使用できません

#### MessageTrayの型制限を廃止しました
これまでMessageTrayにおける型は参照型だけでしたが、Publisherとしての役割を損ねてしまうため型の制限を廃して値型でも扱えるように変更しました
bool変数1つ分サイズが大きくなります
大きな影響はないと思いますが、ご注意ください