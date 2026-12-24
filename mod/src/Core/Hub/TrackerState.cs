using UnityEngine;

namespace BigWalkArchipelago.Core.Hub
{
    // What the trackers show, worked out on the host: checked, hinted and in logic.
    internal static class TrackerState
    {
        private const float RecountSeconds = 3f;

        internal static HashSet<long> Checked { get; private set; } = new();
        internal static HashSet<long> Hinted { get; private set; } = new();
        internal static bool Ready { get; private set; }

        // In the apworld's order; null when the seed's logic is unknown.
        internal static List<(long id, string name)> InLogic { get; private set; }

        private static HashSet<long> _inLogicIds = new();
        private static ApLogic _logic;
        private static int _itemCount;
        private static float _recountAt;

        // Without the logic, nothing is said to be out of it.
        internal static bool IsInLogic(long id) => InLogic == null || _inLogicIds.Contains(id);

        internal static void Tick()
        {
            if (Time.unscaledTime < _recountAt)
                return;
            _recountAt = Time.unscaledTime + RecountSeconds;

            var connection = ApRuntime.Current;
            if (connection == null || connection.Status != ApConnection.ConnectionStatus.Connected)
            {
                Ready = false;
                return;
            }

            try
            {
                Checked = connection.CheckedLocations();
                Hinted = connection.HintedLocations();
                UpdateLogic(connection);
                Ready = true;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"[{nameof(TrackerState)}] {ex.Message}");
            }
        }

        // Only items change what is in logic: nothing to work out until another one comes.
        private static void UpdateLogic(ApConnection connection)
        {
            var logic = connection.SlotData?.Logic;
            var items = connection.ReceivedItems();
            if (logic == _logic && items.Count == _itemCount)
                return;

            List<(long id, string name)> inLogic = null;
            var ids = new HashSet<long>();
            if (logic != null)
            {
                var received = new Dictionary<string, int>();
                foreach (var item in items)
                    received[item.ItemName] = received.TryGetValue(item.ItemName, out var count) ? count + 1 : 1;
                inLogic = logic.InLogic(received);
                foreach (var (id, _) in inLogic)
                    ids.Add(id);
                Plugin.Log.LogInfo($"[{nameof(TrackerState)}] {items.Count} item(s) received, {ids.Count} check(s) in logic.");
            }
            InLogic = inLogic;
            _inLogicIds = ids;
            _logic = logic;
            _itemCount = items.Count;
        }
    }
}
