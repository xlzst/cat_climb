using UnityEngine;

namespace MyProject
{
    public class Enemy : MonoBehaviour
    {
        public void TakeDamage()
        {
            Debug.Log($"[Enemy] {gameObject.name} took damage and was defeated!");

            int defeated = Mathf.Max(PlayerPrefs.GetInt("CatClimb_DefeatedEnemies", 0), SaveData.Current.lifetimeDefeatedEnemies) + 1;
            PlayerPrefs.SetInt("CatClimb_DefeatedEnemies", defeated);
            SaveData.Current.lifetimeDefeatedEnemies = defeated;
            SaveData.MarkDirty();

            GameManager.Instance?.RecordMouseDefeated();
            Haptics.Medium();

            // Deactivate the enemy GameObject to recycle it back into the PlatformManager's pool
            gameObject.SetActive(false);
        }
    }
}
