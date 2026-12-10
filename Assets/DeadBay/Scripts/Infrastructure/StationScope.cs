using DeadBay.Application;
using DeadBay.Domain;
using DeadBay.Presentation.Hud;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace DeadBay.Infrastructure
{
    public class StationScope : LifetimeScope
    {
        [SerializeField] private FieldPlayer _player;
        [SerializeField] private StationListener _creature;
        [SerializeField] private StationAudio _audio;
        [SerializeField] private StationHud _hud;
        [SerializeField] private StationDevice[] _devices;

        public void SetUp(FieldPlayer player, StationListener creature, StationAudio audio,
            StationHud hud, StationDevice[] devices)
        {
            _player = player;
            _creature = creature;
            _audio = audio;
            _hud = hud;
            _devices = devices;
        }

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<StationRun>(Lifetime.Scoped);
            builder.Register<HearingModel>(Lifetime.Scoped);
            builder.Register<StationNavigation>(Lifetime.Scoped);
            builder.RegisterInstance(_player);
            builder.RegisterInstance(_creature);
            builder.RegisterInstance(_audio);
            builder.RegisterInstance(_hud);
            builder.RegisterInstance(_devices);
            builder.RegisterEntryPoint<StationPresenter>();
        }
    }
}
