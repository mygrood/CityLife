using ICities;
using CityLife.UI;

namespace CityLife.Core
{
    public sealed class ChronicleStorage : SerializableDataExtensionBase
    {
        private const string Key = "CityLife.Chronicle";
        private static byte[] loaded;
        private static bool preserve;

        public override void OnLoadData()
        {
            loaded = null;
            preserve = false;
            try { loaded = serializableDataManager.LoadData(Key); }
            catch (System.Exception ex)
            {
                preserve = true;
                UnityEngine.Debug.LogError("[CityLife] " + ex);
            }
        }

        internal static Overview Begin(bool newGame)
        {
            var model = new Overview();
            if (newGame)
            {
                preserve = false;
                model.Journal.NewCity = true;
            }
            else if (loaded != null && loaded.Length != 0)
            {
                try { model.Journal.Load(loaded); }
                catch (System.Exception ex)
                {
                    // Чужую версию хроники не затираем.
                    preserve = true;
                    UnityEngine.Debug.LogError("[CityLife] " + ex);
                    model = new Overview();
                }
            }
            loaded = null;
            return model;
        }

        public override void OnSaveData()
        {
            var model = Overview.Active;
            if (model != null && !preserve)
                serializableDataManager.SaveData(Key, model.Journal.Save());
        }
    }
}
