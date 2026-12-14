using ClassicCity.Game;
using UnityEngine;

namespace ClassicCity.Skins
{
    /// <summary>
    /// A skin is everything the player sees and hears: map view, sprites, HUD, sounds and texts. The simulation
    /// (<see cref="SimHost"/>) is shared, so switching skins keeps the city exactly as it is.
    /// </summary>
    public interface ISkin
    {
        string DisplayName { get; }
        /// <summary>Builds the skin's objects under <paramref name="root"/> and subscribes to the host.</summary>
        void Attach(SimHost host, MapInput input, Camera cam, Transform root);
        /// <summary>Unsubscribes; the caller destroys <c>root</c>.</summary>
        void Detach();
    }
}
