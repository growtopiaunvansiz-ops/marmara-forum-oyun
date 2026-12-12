using UnityEditor;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Oyun (Play) acikken kod degisirse Unity hemen derleyip her seyi yeniden yukler; bu oyunda hareket, menu
    /// dugmeleri ve ag baglantisini bozuyordu. Bu ayar: degisen kod ancak oyun durdurulunca derlenir
    /// (Edit > Preferences > General > Script Changes While Playing = Recompile After Finished Playing).
    /// </summary>
    [InitializeOnLoad]
    static class NoRecompileInPlay
    {
        static NoRecompileInPlay()
        {
            const string key = "ScriptCompilationDuringPlay";   // 0: derle ve devam et, 1: oyun bitince derle, 2: oyunu durdur ve derle
            if (EditorPrefs.GetInt(key, 0) != 1) EditorPrefs.SetInt(key, 1);
        }
    }
}
