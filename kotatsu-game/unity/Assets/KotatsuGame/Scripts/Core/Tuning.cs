using System;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>All gameplay numbers in one place. Edit them on the Kotatsu Game object in the Inspector.</summary>
    [Serializable]
    public class Tuning
    {
        [Header("回転数 (RPM)")]
        public float startRpm = 320f;
        public float maxRpm = 9999f;
        [Tooltip("毎秒、必ず減る回転数")] public float rpmDecayBase = 7f;
        [Tooltip("毎秒、今の回転数に対して減る割合")] public float rpmDecayRate = 0.012f;
        [Tooltip("呑んだときの最低ボーナス")] public float gainBase = 10f;
        [Tooltip("自分と同じ大きさの物を呑んだときの追加ボーナス")] public float gainScale = 70f;
        public float personBonus = 1.6f;
        public float enemyBonus = 2.5f;
        public float breakGain = 15f;
        public float flickGain = 40f;
        public float bumpLoss = 8f;

        [Header("破壊できる回転数のライン")]
        public int rpmFusuma = 250;
        public int rpmGlass = 700;
        public int rpmInnerWall = 600;
        public int rpmOuterWall = 900;
        public int rpmFence = 1200;
        public int rpmFlickPerson = 1500;
        public int rpmHouse = 2200;
        public int rpmFlickCar = 2500;
        public int rpmBuilding = 4000;
        [Tooltip("自分の何倍の大きさまで壊せるか")] public float breakSizeRatio = 5f;

        [Header("大きさ")]
        public float startSize = 1f;
        [Tooltip("自分の大きさ×この値 までの物を呑める")] public float swallowRatio = 1f;
        [Tooltip("呑んだ物の体積がどれだけ自分に足されるか")] public float growthK = 1.2f;

        [Header("移動")]
        public float baseSpeed = 2.6f;
        public float speedPerRpm = 0.0016f;
        public float accel = 9f;

        [Header("敵")]
        public int maxEnemies = 14;
        public int heatPerEnemy = 12;
        public float spawnInterval = 2.2f;
        public int momWaveEvery = 120;
        public int dmgPolice = 110;
        public int dmgMom = 130;
        public int dmgCar = 260;
        public float stunTime = 5f;
    }
}
