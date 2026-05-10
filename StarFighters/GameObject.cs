using System.Windows;
using System.Windows.Controls;

namespace StarWarsChronicles
{
    public abstract class GameObject
    {
        public double X, Y, Width, Height;
        public bool IsAlive = true;
        public UIElement Visual;
        public Rect Bounds => new Rect(X, Y, Width, Height);
        public bool CollidesWith(GameObject o) => IsAlive && o.IsAlive && Bounds.IntersectsWith(o.Bounds);
        public virtual void UpdatePosition()
        {
            if (Visual == null) return;
            Canvas.SetLeft(Visual, X);
            Canvas.SetTop(Visual, Y);
        }
    }
}
