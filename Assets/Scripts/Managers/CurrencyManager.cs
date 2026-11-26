using UnityEngine;

namespace YummySort.Managers
{
    public class CurrencyManager : Singleton<CurrencyManager>
    {
        private const string COINS_KEY = "PlayerCoins";
        private const string HEARTS_KEY = "PlayerHearts";

        public int Coins { get; private set; }
        public int Hearts { get; private set; }

        public event System.Action<int> OnCoinsChanged;
        public event System.Action<int> OnHeartsChanged;

        protected override void Awake()
        {
            base.Awake();
            LoadCurrency();
        }

        private void LoadCurrency()
        {
            Coins = PlayerPrefs.GetInt(COINS_KEY, 100); // Default 100 coins
            Hearts = PlayerPrefs.GetInt(HEARTS_KEY, 5); // Default 5 hearts
        }

        public void AddCoins(int amount)
        {
            Coins += amount;
            SaveCoins();
            OnCoinsChanged?.Invoke(Coins);
        }

        public bool TrySpendCoins(int amount)
        {
            if (Coins >= amount)
            {
                Coins -= amount;
                SaveCoins();
                OnCoinsChanged?.Invoke(Coins);
                return true;
            }
            return false;
        }

        public void AddHearts(int amount)
        {
            Hearts += amount;
            SaveHearts();
            OnHeartsChanged?.Invoke(Hearts);
        }

        public bool TrySpendHeart()
        {
            if (Hearts > 0)
            {
                Hearts--;
                SaveHearts();
                OnHeartsChanged?.Invoke(Hearts);
                return true;
            }
            return false;
        }

        private void SaveCoins()
        {
            PlayerPrefs.SetInt(COINS_KEY, Coins);
            PlayerPrefs.Save();
        }

        private void SaveHearts()
        {
            PlayerPrefs.SetInt(HEARTS_KEY, Hearts);
            PlayerPrefs.Save();
        }
    }
}
