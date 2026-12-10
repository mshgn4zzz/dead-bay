namespace DeadBay.Core.Tests
{
    public class ChangeCounter
    {
        public int Count { get; private set; }

        public void OnChanged()
        {
            Count++;
        }
    }
}
