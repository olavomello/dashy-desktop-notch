using Dashy.Core.Storage;

namespace Dashy.Core.Settings;

public sealed class SettingsStore(string path, TimeProvider time)
    : JsonStore<AppSettings>(path, time, settings => settings.Sanitize());
