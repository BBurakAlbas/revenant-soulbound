using UnityEngine;
using UnityEngine.UI;

namespace Revenant
{
    /// <summary>Ayarlar: ses seviyeleri, ekran sarsıntısı, tam ekran, ilerlemeyi sıfırla.</summary>
    public class SettingsPanel : UIPanel
    {
        public Slider master;
        public Slider music;
        public Slider sfx;
        public Toggle shake;
        public Toggle fullscreen;
        public Text resetLabel;

        float resetArmedUntil;

        public override void Open()
        {
            base.Open();
            master.SetValueWithoutNotify(SaveData.MasterVolume);
            music.SetValueWithoutNotify(SaveData.MusicVolume);
            sfx.SetValueWithoutNotify(SaveData.SfxVolume);
            shake.SetIsOnWithoutNotify(SaveData.ScreenShake);
            fullscreen.SetIsOnWithoutNotify(SaveData.Fullscreen);
            resetLabel.text = "İLERLEMEYİ SIFIRLA";
        }

        public void SetMaster(float v)
        {
            SaveData.MasterVolume = v;
            AudioListener.volume = v;
        }

        public void SetMusic(float v)
        {
            SaveData.MusicVolume = v;
            if (AudioManager.I != null) AudioManager.I.RefreshMusicVolume();
        }

        public void SetSfx(float v) => SaveData.SfxVolume = v;

        public void SetShake(bool v) => SaveData.ScreenShake = v;

        public void SetFullscreen(bool v)
        {
            SaveData.Fullscreen = v;
            SaveData.ApplySettings();
        }

        /// <summary>İki kez basınca tüm ilerlemeyi siler.</summary>
        public void ResetProgress()
        {
            if (Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = Time.unscaledTime + 3f;
                resetLabel.text = "EMİN MİSİN? TEKRAR BAS";
                return;
            }
            SaveData.ResetProgress();
            resetLabel.text = "SIFIRLANDI";
            var menu = FindFirstObjectByType<MainMenu>();
            if (menu != null) menu.Refresh();
        }
    }
}
