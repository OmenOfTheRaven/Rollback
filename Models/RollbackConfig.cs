namespace RollbackPlugin.Models
{
    /// <summary>
    /// Plugin configuration, deserialized from tshock/rollback/config.json.
    /// Field initializers are defaults for keys missing from older configs.
    /// </summary>
    public class RollbackConfig
    {
        public bool Enabled = true;
        public bool PersistToDisk = false;
        public int RetentionMinutes = 120;
    }
}
