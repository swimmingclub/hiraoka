using System;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>All gameplay numbers in one place. Edit them on the Kotatsu Game object in the Inspector.</summary>
    [Serializable]
    public class Tuning
    {
        [Header("回転数 (RPM)")]
        public float startRpm = 300f;
        [Tooltip("毎秒、必ず減る回転数")] public float rpmDecayBase = 6f;
        [Tooltip("毎秒、今の回転数に対して減る割合")] public float rpmDecayRate = 0.01f;
        [Tooltip("呑んだときの最低ボーナス")] public float gainBase = 12f;
        [Tooltip("物の大きさ 1m あたりの追加ボーナス")] public float gainPerBulk = 40f;
        public float personBonus = 1.5f;
        public float enemyBonus = 2f;
        public float breakGain = 15f;
        public float bumpLoss = 8f;

        [Header("呑みこめる大きさ（コタツの大きさは変わらない）")]
        [Tooltip("この大きさ(m)までは最初から呑める")] public float freeBulk = 0.35f;
        [Tooltip("それより 1m 大きいごとに必要になる回転数")] public float rpmPerBulk = 1000f;

        [Header("壊せる回転数")]
        public int rpmFusuma = 400;
        public int rpmInnerWall = 800;
        public int rpmGlass = 900;
        [Tooltip("壁はこの速さ(m/s)以上で押しこまないと壊れない")] public float ramSpeed = 1.5f;
        [Tooltip("家ステージの外壁は壊れない。外のステージ用")] public int rpmOuterWall = 900;
        public int rpmFence = 1200;
        public int rpmHouse = 2200;
        public int rpmBuilding = 4000;

        [Header("機動力（回転数がステージの最大に近づくほど上がる）")]
        public float speedMin = 2.4f;
        public float speedMax = 8.5f;
        [Tooltip("回転数が低いときの加速・切り返し。小さいほど重い")] public float accelMin = 3.5f;
        public float accelMax = 26f;

        [Header("敵（回転数がこれ未満だと襲ってくる・以上だと逃げる）")]
        public int powerBrother = 250;
        public int powerSister = 600;
        public int powerGrandma = 800;
        public int powerGrandpa = 1000;
        public int powerFather = 1300;
        public int powerPolice = 1500;
        public int powerMother = 1800;
        [Tooltip("強い敵がコタツに気づく距離(m)")] public float aggroRange = 9f;
        [Tooltip("弱い敵が逃げ出す距離(m)")] public float fleeRange = 6f;

        [Header("ステージ")]
        [Tooltip("家の中の物をこの割合(%)呑みこんだらクリア")] public int clearPercent = 90;
        [Tooltip("この割合(%)まで進むと警察がやってくる")] public int policePercent = 50;

        /// <summary>RPM needed to swallow an object of this size, rounded to 50.</summary>
        public int NeedRpm(float bulk) => Mathf.Max(0, Mathf.CeilToInt((bulk - freeBulk) * rpmPerBulk / 50f) * 50);
    }
}
