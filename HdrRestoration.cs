record MonitorState(uint Low, int High, uint Id, bool Enabled, string? DevicePath = null);

static class HdrRestoration
{
    public static List<MonitorState> CheckAndApply(
        List<MonitorState> saved,
        Func<List<MonitorState>> read,
        Action<MonitorState, bool> set,
        bool apply,
        Action<string> log)
    {
        List<MonitorState> active;
        try
        {
            active = read();
        }
        catch (Exception e)
        {
            if (!apply)
                log("HDR復元の再確認でディスプレイを取得できません: " + e.Message);
            return saved;
        }

        var pending = new List<MonitorState>();
        foreach (var original in saved)
        {
            var matches = active.Where(monitor => SameDisplay(original, monitor)).Take(2).ToArray();
            if (matches.Length != 1)
            {
                pending.Add(original);
                if (!apply)
                {
                    var reason = matches.Length > 1 ? "一致する画面が複数あります"
                        : original.DevicePath == null ? "旧記録のアダプターIDと出力IDに一致する画面がありません"
                        : "保存したモニターのデバイスパスに一致する画面がありません";
                    log($"HDR復元先未確定（保存時の出力ID={original.Id}）: {reason}");
                }
                continue;
            }

            var current = matches[0];
            if (current.Enabled == original.Enabled)
                continue;

            pending.Add(original);
            if (!apply)
            {
                log($"HDRが元の状態に戻ったことを確認できません（出力ID={current.Id}）");
                continue;
            }

            try { set(current, original.Enabled); }
            catch (Exception e) { log("HDR復元エラー: " + e.Message); }
        }
        return pending;
    }

    private static bool SameDisplay(MonitorState saved, MonitorState current) =>
        string.IsNullOrEmpty(saved.DevicePath)
            ? saved.Low == current.Low && saved.High == current.High && saved.Id == current.Id
            : string.Equals(saved.DevicePath, current.DevicePath, StringComparison.OrdinalIgnoreCase);
}
