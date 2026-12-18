var c = UnityEngine.Object.FindAnyObjectByType<FishingRodCaster>();
typeof(FishingRodCaster).GetMethod("Cast", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(c, new object[] { 0.8f });
return "cast charging=" + c.IsCharging;
