using UnityEngine;
using System;

namespace FrameWork
{
    public class Manager : MonoBehaviour
    {
        static Manager instance = null;
        [SerializeReference, SerializeReferenceDropdown] FWSystem[] systems;
        [SerializeReference, SerializeReferenceDropdown] FWSystem[] debug;

        public static Manager Instance
        {
            get => instance;
            private set
            {
                if (instance == null)
                {
                    instance = value;
                    DontDestroyOnLoad(value.gameObject);
                }
                else if (instance != value)
                    Destroy(value);
            }
        }

        void Awake()
        {
            Instance = this;
            InitializeSystems();
        }

        void InitializeSystems()
        {
            foreach (var system in systems)
                system.Init();
        }

        void Update()
        {
            foreach (var system in systems)
                system.UpdateSystem();
        }

        public void Reset()
        {
            foreach (var system in systems)
                system.Reset();
        }
    }
}