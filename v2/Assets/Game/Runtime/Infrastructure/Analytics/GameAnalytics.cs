using System.Collections.Generic;
using UnityEngine;

namespace SnakeApple.Infrastructure.Analytics
{
    public interface IAnalyticsSink
    {
        void Record(string name, IReadOnlyDictionary<string, object> parameters);
    }

    // Game events, independent of any analytics SDK. A backend (see Runtime/Integrations/Analytics) assigns Sink once
    // it is allowed to collect; events raised before that wait in a short queue. Without a backend nothing leaves
    // the device. Event and parameter names must match the schema in Doc/09-Release/monetization.md.
    public static class GameAnalytics
    {
        private const int MaxPending = 100;

        private static readonly Queue<KeyValuePair<string, Dictionary<string, object>>> Pending =
            new Queue<KeyValuePair<string, Dictionary<string, object>>>();

        private static IAnalyticsSink sink;

        public static IAnalyticsSink Sink
        {
            set
            {
                sink = value;
                while (sink != null && Pending.Count > 0)
                {
                    var item = Pending.Dequeue();
                    sink.Record(item.Key, item.Value);
                }
            }
        }

        public static void Level(string name, string mode, int level, params (string Key, object Value)[] extra)
        {
            var parameters = new Dictionary<string, object> { { "levelMode", mode }, { "levelNumber", level } };
            foreach (var pair in extra) parameters[pair.Key] = pair.Value;
            Track(name, parameters);
        }

        public static void Event(string name, params (string Key, object Value)[] values)
        {
            var parameters = new Dictionary<string, object>();
            foreach (var pair in values) parameters[pair.Key] = pair.Value;
            Track(name, parameters);
        }

        private static void Track(string name, Dictionary<string, object> parameters)
        {
            if (Debug.isDebugBuild) Debug.Log($"[Analytics] {name} {string.Join(", ", parameters)}");
            if (sink != null)
            {
                sink.Record(name, parameters);
                return;
            }

            if (Pending.Count >= MaxPending) Pending.Dequeue();
            Pending.Enqueue(new KeyValuePair<string, Dictionary<string, object>>(name, parameters));
        }
    }
}
