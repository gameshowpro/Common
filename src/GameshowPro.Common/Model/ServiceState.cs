namespace GameshowPro.Common.Model;
// MsgPack104: these formatters own their wire form, which MessagePack 3 peers (and non-.NET emitters) write and read byte for
// byte. Strings are written and read directly so that an application's string formatter cannot change that form.
#pragma warning disable MsgPack104

/// <summary>
/// Data describing a service state update.
/// <remarks>Docs added by AI.</remarks>
/// </summary>
/// <param name="State">The new aggregate state of the service.</param>
/// <param name="Detail">Optional detail text.</param>
/// <param name="Progress">Optional progress from 0 to 1, or null for indeterminate.</param>
public record ServiceStateUpdate(RemoteServiceStates State, string? Detail, double? Progress);
/// <summary>
/// Record representing the state of a service.
/// </summary>
/// <remarks>
/// Useful for transferring state details between services.
/// Subclasses may extend ServiceState to add a list of sub-services to give a more detailed report of the current state, e.g. Sounds are OK, GPI card not found.
/// </remarks>
[MessagePackObject, MessagePackFormatter(typeof(MsgPackResolver<,>))]
public partial class ServiceState : INotifyPropertyChanged, IEquatable<ServiceState>
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? AllUpdated;
    public event EventHandler<bool>? IsConnectedChanged;
    [IgnoreMember]
    private readonly Func<ServiceState, ServiceStateUpdate>? _serviceStateAggregator;
    /// <summary>
    /// Delegate which may be used with dispatcher to ensure calls to <see cref="UpdateChildren(IEnumerable{ServiceState}?)" /> are invoked on the intended thread.
    /// </summary>
    [IgnoreMember, IgnoreDataMember]
    public Func<IEnumerable<ServiceState>?, bool> UpdateChildrenDelegate { get; }
    /// <summary>
    /// Delegate which may be used with dispatcher to ensure calls to <see cref="UpdateFrom(ServiceState)" /> are invoked on the intended thread.
    /// </summary>
    [IgnoreMember, IgnoreDataMember]
    public Func<ServiceState, bool> UpdateFromDelegate { get; }
    /// <summary>
    /// Delegate which may be used with dispatcher to ensure calls to <see cref="SetAll(RemoteServiceStates, string?, double?)" /> are invoked on the intended thread.
    /// </summary>
    [IgnoreMember, IgnoreDataMember]
    public Action<RemoteServiceStates, string?, double?> SetAllDelegate { get; }

    public static ServiceState CreateUnknown(string key, string name)
        => new
        (
            key,
            name,
            [],
            RemoteServiceStates.Disconnected,
            "Unknown",
            0,
            GetAggregateState
        );

    public static ServiceState CreateUnknown(string name)
        => CreateUnknown(name, name);

    /// <summary>
    /// Create service state with manual values that will not be automatically aggregated. Default JSON constructor.
    /// </summary>
    /// <param name="key"></param>
    /// <param name="name"></param>
    /// <param name="aggregateState"></param>
    /// <param name="detail"></param>
    /// <param name="progress"></param>
    /// <param name="children"></param>
    [JsonConstructor, SerializationConstructor]
    public ServiceState(string key, string? name, RemoteServiceStates? aggregateState, string? detail, double? progress, IDictionary<string, ServiceState>? children) :
        this
        (
            key,
            name ?? key,
            children is null ? [] : [with(children)],
            aggregateState ?? RemoteServiceStates.Disconnected,
            detail,
            progress,
            null
        )
    {
    }

    /// <summary>
    /// The base-level constructor. By this point, if any aggregators are null, we presume that no automatic aggregation is required.
    /// </summary>
    /// <param name="key"></param>
    /// <param name="name"></param>
    /// <param name="aggregateState"></param>
    /// <param name="detail"></param>
    /// <param name="children"></param>
    /// <param name="progress"></param>
    /// <param name="serviceStateAggregator"></param>
    public ServiceState(
        string key,
        string name,
        ObservableDictionary<string, ServiceState> children,
        RemoteServiceStates aggregateState,
        string? detail,
        double? progress,
        Func<ServiceState, ServiceStateUpdate>? serviceStateAggregator
    )
    {
        UpdateChildrenDelegate = new(UpdateChildren);
        UpdateFromDelegate = new(UpdateFrom);
        SetAllDelegate = new(SetAll);
        Key = key;
        Name = name;
        Children = children;
        AggregateState = aggregateState;
        Detail = detail;
        Progress = progress;
        if (serviceStateAggregator is not null)
        {
            _serviceStateAggregator = serviceStateAggregator;
            Children.ItemPropertyChanged += InvokeServiceStateAggregator;
            Children.CollectionChanged += (s, e) => SetAll(_serviceStateAggregator.Invoke(this));
            _ = serviceStateAggregator.Invoke(this);
        }
    }

    private void InvokeServiceStateAggregator(object? sender, PropertyChangedEventArgs e)
    {
        if (_serviceStateAggregator is not null &&
            (e.PropertyName == nameof(AggregateState) ||
             e.PropertyName == nameof(Detail) ||
             e.PropertyName == nameof(Progress)))
        {
            ServiceStateUpdate update = _serviceStateAggregator.Invoke(this);
            SetAll(update);
        }
    }

    /// <summary>
    /// Create service state with key but without any children and automatic aggregation..
    /// </summary>
    public ServiceState
        (
            string key,
            string name,
            RemoteServiceStates aggregateState,
            string? detail,
            double? progress
        )
        :
        this
        (
            key,
            name,
            [],
            aggregateState,
            detail,
            progress,
            GetAggregateState
        )
    { }

    /// <summary>
    /// Create service state without any children and automatic aggregation.
    /// </summary>
    public ServiceState
        (
            string name,
            RemoteServiceStates aggregateState,
            string? detail,
            double? progress
        )
        :
        this
        (
            name,
            name,
            aggregateState,
            detail,
            progress
        )
    { }

    public ServiceState(string name)
        :
        this
        (
            name,
            RemoteServiceStates.Disconnected,
            null,
            0
        )
    { }

    public ServiceState(string key, string name, IEnumerable<string> children)
    :
    this
    (
        key,
        name,
        children,
        GetAggregateState
    )
    { }

    public ServiceState(string name, IEnumerable<string> children)
    :
    this
    (
        name,
        name,
        children
    )
    { }


    /// <summary>
    /// Create service state with key and named children in default states and automatic aggregation.
    /// </summary>
    public ServiceState
        (
            string key,
            string name,
            IEnumerable<string> children,
            Func<ServiceState, ServiceStateUpdate> serviceStateAggregator
        )
        :
        this
        (
            key,
            name,
            [with(children.Select(static s => new ServiceState(s)).ToDictionary(static s => s.Key))],
            RemoteServiceStates.Disconnected,
            null,
            null,
            serviceStateAggregator
      )
    { }

    /// <summary>
    /// Create service state with key and named children in default states and automatic aggregation.
    /// </summary>
    public ServiceState
        (
            string name,
            IEnumerable<string> children,
            Func<ServiceState, ServiceStateUpdate> serviceStateAggregator
        )
        :
        this
        (
            name,
            name,
            children,
            serviceStateAggregator
      )
    { }

    /// <summary>
    /// Create service state with key and pre-created children in default states and automatic aggregation.
    /// </summary>
    public ServiceState
        (
            string key,
            string name,
            IEnumerable<ServiceState> children,
            Func<ServiceState, ServiceStateUpdate> serviceStateAggregator
        )
        :
        this
        (
            key,
            name,
            [with(children.ToDictionary(static s => s.Key))],
            RemoteServiceStates.Disconnected,
            null,
            null,
            serviceStateAggregator
      )
    { }

    /// <summary>
    /// Create service state with key and pre-created children in default states and specified aggregation.
    /// </summary>
    public ServiceState
        (
            string name,
            IEnumerable<ServiceState> children,
            Func<ServiceState, ServiceStateUpdate> serviceStateAggregator
        )
        :
        this
        (
            name,
            name,
            children,
            serviceStateAggregator
      )
    { }

    /// <summary>
    /// Create service state with key and pre-created children in default states and no default aggregation.
    /// </summary>
    public ServiceState
        (
            string name,
            IEnumerable<ServiceState> children
        )
        :
        this
        (
            name,
            name,
            children,
            GetAggregateState
      )
    { }

    [Key(0), DataMember]
    public string Key { get; }
    [Key(1), DataMember]
    public string Name { get; }

    [Key(2), DataMember]
    public RemoteServiceStates AggregateState
    {
        get;
        set
        {
            if (field != value)
            {
                bool isConnected = value == RemoteServiceStates.Connected;
                bool wasConnected = field == RemoteServiceStates.Connected;
                field = value;
                if (wasConnected != isConnected)
                {
                    IsConnectedChanged?.Invoke(this, isConnected);
                }
                PropertyChanged?.Invoke(this, new(nameof(AggregateState)));
            }
        }
    }

    [Key(3), DataMember]
    public string? Detail
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Detail)));
            }
        }
    }

    [Key(4), DataMember]
    public double? Progress
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Progress)));
            }
        }
    }

    [Key(5), DataMember]
    public ObservableDictionary<string, ServiceState> Children { get; }

    public ServiceStateUpdate AsUpdate()
        => new(AggregateState, Detail, Progress);

    public void SetAll(ServiceStateUpdate serviceStateUpdate)
        => SetAll(serviceStateUpdate.State, serviceStateUpdate.Detail, serviceStateUpdate.Progress);

    public void SetAll(RemoteServiceStates aggregateState, string? detail = "", double? progress = 0)
    {
        List<string> changes = [with(capacity: 3)];
        if (AggregateState != aggregateState)
        {
            AggregateState = aggregateState;
            changes.Add(nameof(AggregateState));
        }
        if (Detail != detail)
        {
            Detail = detail;
            changes.Add(nameof(Detail));
        }
        if (Progress != progress)
        {
            Progress = progress;
            changes.Add(nameof(Progress));
        }
        changes.ForEach(s => PropertyChanged?.Invoke(this, new(s)));
        AllUpdated?.Invoke(this, new());
    }

    public static ServiceStateUpdate GetAggregateState(ServiceState state)
    {
        double? progress = state.Children.Any(static s => s.Value.Progress is null) ? null : state.Children.Average(static s => s.Value.Progress) ?? 0;

        if (state.Children.All(static s => s.Value.AggregateState == RemoteServiceStates.Connected))
        {
            return new(RemoteServiceStates.Connected, "OK", progress);
        }
        else if (state.Children.All(static s => s.Value.AggregateState == RemoteServiceStates.Disconnected))
        {
            return new(RemoteServiceStates.Disconnected, "Disconnected", progress);
        }
        else
        {
            List<ServiceState> notConnected = [.. state.Children.Values.Where(static s => s.AggregateState != RemoteServiceStates.Connected)];
            string? message = notConnected.Count == 1 ? notConnected[0].Detail ?? "1 warning" : $"{notConnected.Count} warnings";
            return new(RemoteServiceStates.Warning, message, progress);
        }
    }

    // Nullable parameters: callers legitimately compare against null (`state != null`), and declaring the
    // parameters non-nullable made every such comparison a CS8604/CS8625 warning in consumers.
    public static bool operator ==(ServiceState? obj1, ServiceState? obj2)
    {
        if (ReferenceEquals(obj1, obj2))
        {
            return true;
        }
        return obj1 is not null && obj1.Equals(obj2);
    }

    public static bool operator !=(ServiceState? obj1, ServiceState? obj2) => !(obj1 == obj2);

    public bool Equals(ServiceState? other)
    {
        if (other is null)
        {
            return false;
        }
        return ReferenceEquals(this, other)
            || (other.Name == Name
                && other.Detail == Detail
                && other.AggregateState == AggregateState
                && other.Progress == Progress
                && other.Children.SequenceEqual(Children));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ServiceState);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hashCode = Name.GetHashCode();
            hashCode = (hashCode * 397) ^ (Detail?.GetHashCode() ?? 1);
            hashCode = (hashCode * 397) ^ AggregateState.GetHashCode();
            hashCode = (hashCode * 397) ^ Progress.GetHashCode();
            // Enumerate through the generic interface: ObservableDictionary's public GetEnumerator is the non-generic
            // IDictionaryEnumerator, which yields DictionaryEntry and cannot be cast to KeyValuePair.
            foreach (KeyValuePair<string, ServiceState> child in (IEnumerable<KeyValuePair<string, ServiceState>>)Children)
            {
                hashCode = (hashCode * 397) ^ child.Key.GetHashCode();
                hashCode = (hashCode * 397) ^ child.Value.GetHashCode();
            }
            return hashCode;
        }
    }

    public void UpdateChildren(params ServiceState[] children)
        => UpdateChildren((IEnumerable<ServiceState>)children);

    /// <summary>
    /// Update the children of this <see cref="ServiceState"/>, returning true if any change was made to any of them.
    /// </summary>
    public bool UpdateChildren(IEnumerable<ServiceState>? children)
    {
        bool change = false;
        if (children is null)
        {
            change = Children.Count != 0;
            Children.Clear();
            return change;
        }
        HashSet<string> remainingKeys = [.. Children.Keys];
        foreach (ServiceState child in children)
        {
            if (Children.TryGetValue(child.Key, out ServiceState? existingChild))
            {
                change = existingChild.UpdateFrom(child) || change;
                _ = remainingKeys.Remove(child.Key);
            }
            else
            {
                change = true;
                Children.Add(child.Key, child);
            }
        }
        foreach (string key in remainingKeys)
        {
            change = true;
            _ = Children.Remove(key);
        }
        return change;
    }

    /// <summary>
    /// Update this <see cref="ServiceState"/> from another, including children, returning true if any change was made.
    /// </summary>
    public bool UpdateFrom(ServiceState other)
        => UpdateFrom(other, true);

    /// <summary>
    /// Update this <see cref="ServiceState"/> from another, optionally including children, returning true if any change was made.
    /// </summary>
    public bool UpdateFrom(ServiceState other, bool includeChildren)
    {
        bool change = false;
        if (AggregateState != other.AggregateState)
        {
            change = true;
            AggregateState = other.AggregateState;
        }
        if (Detail != other.Detail)
        {
            change = true;
            Detail = other.Detail;
        }
        if (Progress != other.Progress)
        {
            change = true;
            Progress = other.Progress;
        }
        if (includeChildren)
        {
            change = UpdateChildren(other.Children.Values) || change;
        }
        if (change)
        {
            AllUpdated?.Invoke(this, new());
        }
        return change;
    }
    /// <summary>
    /// MessagePack formatter for <see cref="ServiceState"/>: [Key, Name?, AggregateState as uint8, Detail?, Progress?, Children[]].
    /// Null is written as an empty array. A frozen cross-language contract: see docs/GameshowPro.Common/messagepack.md.
    /// </summary>
    /// <remarks>
    /// The strings and the progress are written directly rather than through the resolver's formatters, so that an
    /// application's string or double formatter cannot change a format that non-.NET peers emit and parse byte for byte.
    /// </remarks>
    public sealed partial class MsgPackResolver<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, ServiceState?>
    {
        private const int CurrentFieldCount = 6;

        public void Initialize(MessagePackFormatterResolver resolver)
        {
        }

        public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref ServiceState? value)
        {
            int fieldCount = buffer.ReadArrayHeader(ref state);
            if (fieldCount < CurrentFieldCount)
            {
                value = fieldCount == 0
                    ? null
                    : throw new MessagePackSerializationException($"Expected at least {CurrentFieldCount} fields. Only found {fieldCount}");
                return;
            }
            // Wire order is [Key, Name?, ...]: field 0 binds to the constructors'
            // leading key parameter; a nil name defaults to the key.
            string key = buffer.ReadString() ?? "Unknown";
            string? name = buffer.ReadString();
            RemoteServiceStates aggregateState = (RemoteServiceStates)buffer.ReadByte();
            string? detail = buffer.ReadString();
            double? progress = buffer.ReadNullableDouble();
            ObservableDictionary<string, ServiceState> children = [];
            int childCount = buffer.ReadArrayHeader(ref state);
            for (int i = 0; i < childCount; i++)
            {
                ServiceState? child = null;
                state.Enter();
                Deserialize(ref buffer, ref state, ref child);
                state.Exit();
                if (child is not null)
                {
                    children.Add(child.Key, child);
                }
            }

            for (int i = CurrentFieldCount; i < fieldCount; i++)
            {
                buffer.Skip();
            }

            value = new ServiceState(key, name, aggregateState, detail, progress, children);
        }

        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, ServiceState? value)
        {
            if (value is null)
            {
                buffer.WriteArrayHeader(0);
                return;
            }
            buffer.WriteArrayHeader(CurrentFieldCount);
            // Wire order is [Key, Name?, ...] - matching Deserialize and the
            // constructors' parameter order. Until 2026-07 this wrote Name
            // first, silently swapping Key and Name across any hop where they
            // differed (masked whenever Key == Name).
            buffer.WriteString(value.Key);
            buffer.WriteString(value.Name);
            // Always the 2-byte uint8 form (0xCC nn), which MessagePack 3's WriteUInt8 wrote; WriteByte would write a fixint.
            buffer.WriteForcedUInt8((byte)value.AggregateState);
            buffer.WriteString(value.Detail);
            if (value.Progress is double progress)
            {
                buffer.WriteDouble(progress);
            }
            else
            {
                buffer.WriteNil();
            }
            buffer.WriteArrayHeader(value.Children.Count);
            foreach (ServiceState child in value.Children.Values)
            {
                state.Enter();
                Serialize(ref buffer, ref state, child);
                state.Exit();
            }
        }
    }
}

