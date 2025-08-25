using UnityEngine;
using System;
using System.Collections.Generic;

namespace Menu
{
    public enum ScreenType
    {
        Splash,
        Main,
        Game
    }

    [System.Serializable]
    public abstract class Screen : MonoBehaviour
    {
        [SerializeField] ScreenType type;

        public ScreenType ScreenType => type;
    }
}