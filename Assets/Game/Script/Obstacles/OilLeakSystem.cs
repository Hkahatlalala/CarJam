using System.Collections.Generic;
using UnityEngine;

namespace CarJam
{
    [DefaultExecutionOrder(150), DisallowMultipleComponent, RequireComponent(typeof(GameManager))]
    public sealed class OilLeakSystem : MonoBehaviour
    {
        public const float TrailLifetimeSeconds = 1f;
        [SerializeField] private Material trailMaterial;
        private GameManager game;
        private readonly Dictionary<RoadTile, Patch> byTile = new Dictionary<RoadTile, Patch>();
        private readonly List<Patch> active = new List<Patch>(32);
        private readonly Stack<Patch> pool = new Stack<Patch>(32);
        private readonly Dictionary<CarController, OilTrailRibbon> ribbons = new Dictionary<CarController, OilTrailRibbon>();
        private readonly Stack<OilTrailRibbon> ribbonPool = new Stack<OilTrailRibbon>();
        private readonly List<OilTrailRibbon> fadingRibbons = new List<OilTrailRibbon>();
        public int ActiveTrailCount => active.Count;
        public int ActiveRibbonCount => ribbons.Count;

        private sealed class Patch
        {
            public RoadTile Tile;
            public double ExpiresAt;
        }

        private void Awake() => game = GetComponent<GameManager>();
        private void OnEnable()
        {
            if (game == null) game = GetComponent<GameManager>();
            game.StateChanged += HandleStateChanged;
        }
        private void OnDisable()
        {
            if (game != null) game.StateChanged -= HandleStateChanged;
            ClearTrails();
        }
        private void HandleStateChanged(GameState state) => ClearTrails();

        public void Deposit(RoadTile tile, CarController source)
        {
            if (!isActiveAndEnabled || game == null || game.IsPaused || game.State != GameState.Running ||
                source == null || !source.LeaksOil || !source.IsRunning || tile == null ||
                game.GridManager.GetTile(tile.Coordinate) != tile) return;
            if (!byTile.TryGetValue(tile, out Patch patch))
            {
                patch = pool.Count > 0 ? pool.Pop() : new Patch();
                patch.Tile = tile;
                byTile.Add(tile, patch); active.Add(patch);
            }
            // Tile hazard timing remains independent of the continuous presentation.
            patch.ExpiresAt = Time.timeAsDouble + TrailLifetimeSeconds;
        }

        public bool IsHazardous(RoadTile tile, CarController car)
        {
            return isActiveAndEnabled && tile != null && car != null && !car.LeaksOil &&
                byTile.TryGetValue(tile, out Patch patch) && Time.timeAsDouble < patch.ExpiresAt;
        }

        public void ClearTrails()
        {
            foreach (Patch patch in active)
            {
                patch.Tile = null;
                pool.Push(patch);
            }
            active.Clear(); byTile.Clear();
            foreach (OilTrailRibbon ribbon in ribbons.Values)
            {
                ribbon.Clear(); ribbon.gameObject.SetActive(false); ribbonPool.Push(ribbon);
            }
            ribbons.Clear();
            foreach (OilTrailRibbon ribbon in fadingRibbons)
            { ribbon.Clear(); ribbon.gameObject.SetActive(false); ribbonPool.Push(ribbon); }
            fadingRibbons.Clear();
        }

        public void BreakRibbon(CarController car)
        {
            if (ribbons.TryGetValue(car, out OilTrailRibbon ribbon))
            { ribbons.Remove(car); fadingRibbons.Add(ribbon); }
        }

        private void Update()
        {
            if (game == null || game.IsPaused || game.State != GameState.Running) return;
            double now = Time.timeAsDouble;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Patch patch = active[i];
                if (patch.Tile == null || now >= patch.ExpiresAt)
                {
                    if (patch.Tile != null) byTile.Remove(patch.Tile);
                    patch.Tile = null; pool.Push(patch); active.RemoveAt(i);
                }
            }
        }

        private void LateUpdate()
        {
            if (game == null || game.IsPaused || game.State != GameState.Running || trailMaterial == null) return;
            double now = Time.timeAsDouble;
            for (int i = 0; i < game.Cars.Count; i++)
            {
                CarController car = game.Cars[i];
                if (car == null || !car.LeaksOil || !car.IsRunning || car.IsFinished || car.IsTeleporting) continue;
                if (!ribbons.TryGetValue(car, out OilTrailRibbon ribbon))
                {
                    if (ribbonPool.Count > 0) ribbon = ribbonPool.Pop();
                    else
                    {
                        var item = new GameObject("OilTrailRibbon"); item.layer = 2;
                        item.transform.SetParent(transform, false); ribbon = item.AddComponent<OilTrailRibbon>();
                    }
                    ribbon.gameObject.SetActive(true);
                    ribbon.Configure(trailMaterial, game.GridManager.WorldUnitsPerTile);
                    ribbons.Add(car, ribbon);
                }
                ribbon.Sample(car.transform.position, car.transform.forward, game.GridManager, now);
            }
            foreach (OilTrailRibbon ribbon in ribbons.Values) ribbon.Rebuild(now);
            for (int i = fadingRibbons.Count - 1; i >= 0; i--)
            {
                OilTrailRibbon ribbon = fadingRibbons[i]; ribbon.Rebuild(now);
                if (ribbon.SampleCount > 0) continue;
                ribbon.Clear(); ribbon.gameObject.SetActive(false); ribbonPool.Push(ribbon); fadingRibbons.RemoveAt(i);
            }
        }
    }
}
