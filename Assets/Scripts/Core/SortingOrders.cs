namespace OrbitSwitch
{
    /// <summary>
    /// スプライトの描画順. 数字が大きいほど手前に描かれる.
    /// 描画の前後関係をここ 1 か所で把握できるようにまとめている.
    /// </summary>
    public static class SortingOrders
    {
        /// <summary>軌道のリング・コアの光.</summary>
        public const int Orbit = 0;
        /// <summary>中心のコア.</summary>
        public const int Core = 1;
        /// <summary>障害物・ジェム.</summary>
        public const int Item = 2;
        /// <summary>プレイヤー.</summary>
        public const int Player = 3;
        /// <summary>破片・残像.</summary>
        public const int Effect = 4;
    }
}
