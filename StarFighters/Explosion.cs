namespace StarWarsChronicles
{
    public class Explosion : GameObject
    {
        public int Frame, MaxFrames = 14;
        public Explosion(double cx, double cy, double size)
        { X=cx-size/2; Y=cy-size/2; Width=size; Height=size; }
    }
}
