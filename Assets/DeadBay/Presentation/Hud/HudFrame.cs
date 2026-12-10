namespace DeadBay.Presentation.Hud
{
    public readonly struct HudFrame
    {
        public HudFrame(
            HudScreen screen,
            int hall,
            string objective,
            string prompt,
            float noise,
            float pump,
            bool isFlashlightOn)
        {
            Screen = screen;
            Hall = hall;
            Objective = objective;
            Prompt = prompt;
            Noise = noise;
            Pump = pump;
            IsFlashlightOn = isFlashlightOn;
        }

        public HudScreen Screen { get; }
        public int Hall { get; }
        public string Objective { get; }
        public string Prompt { get; }
        public float Noise { get; }
        public float Pump { get; }
        public bool IsFlashlightOn { get; }
    }
}
