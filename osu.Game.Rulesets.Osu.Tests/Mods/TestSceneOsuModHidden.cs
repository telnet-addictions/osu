// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    public partial class TestSceneOsuModHidden : OsuModTestScene
    {
        [Test]
        public void TestDefaultBeatmapTest() => CreateModTest(new ModTestData
        {
            Mod = new TestOsuModHidden(),
            Autoplay = true,
            PassCondition = () => checkSomeHit() && objectWithIncreasedVisibilityHasIndex(0)
        });

        [Test]
        public void FirstCircleAfterTwoSpinners() => CreateModTest(new ModTestData
        {
            Mod = new TestOsuModHidden(),
            Autoplay = true,
            CreateBeatmap = () => new Beatmap
            {
                HitObjects = new List<HitObject>
                {
                    new Spinner
                    {
                        Position = new Vector2(256, 192),
                        EndTime = 1000,
                    },
                    new Spinner
                    {
                        Position = new Vector2(256, 192),
                        StartTime = 1200,
                        EndTime = 2200,
                    },
                    new HitCircle
                    {
                        Position = new Vector2(300, 192),
                        StartTime = 3200,
                    },
                    new HitCircle
                    {
                        Position = new Vector2(384, 192),
                        StartTime = 4200,
                    }
                }
            },
            PassCondition = () => checkSomeHit() && objectWithIncreasedVisibilityHasIndex(2)
        });

        [Test]
        public void FirstSliderAfterTwoSpinners() => CreateModTest(new ModTestData
        {
            Mod = new TestOsuModHidden(),
            Autoplay = true,
            CreateBeatmap = () => new Beatmap
            {
                HitObjects = new List<HitObject>
                {
                    new Spinner
                    {
                        Position = new Vector2(256, 192),
                        EndTime = 1000,
                    },
                    new Spinner
                    {
                        Position = new Vector2(256, 192),
                        StartTime = 1200,
                        EndTime = 2200,
                    },
                    new Slider
                    {
                        StartTime = 3200,
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(100, 0), })
                    },
                    new Slider
                    {
                        StartTime = 5200,
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(100, 0), })
                    }
                }
            },
            PassCondition = () => checkSomeHit() && objectWithIncreasedVisibilityHasIndex(2)
        });

        [Test]
        public void TestWithSliderReuse() => CreateModTest(new ModTestData
        {
            Mod = new TestOsuModHidden(),
            Autoplay = true,
            CreateBeatmap = () => new Beatmap
            {
                HitObjects = new List<HitObject>
                {
                    new Slider
                    {
                        StartTime = 1000,
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(100, 0), })
                    },
                    new Slider
                    {
                        StartTime = 4000,
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(100, 0), })
                    },
                }
            },
            PassCondition = checkSomeHit
        });

        [Test]
        public void TestApproachCirclesOnly() => CreateModTest(new ModTestData
        {
            Mod = new OsuModHidden { OnlyFadeApproachCircles = { Value = true } },
            Autoplay = true,
            CreateBeatmap = () => new Beatmap
            {
                HitObjects = new List<HitObject>
                {
                    new HitCircle
                    {
                        StartTime = 1000,
                        Position = new Vector2(206, 142)
                    },
                    new HitCircle
                    {
                        StartTime = 2000,
                        Position = new Vector2(306, 142)
                    },
                    new Slider
                    {
                        StartTime = 3000,
                        Position = new Vector2(156, 242),
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(200, 0), })
                    },
                    new Spinner
                    {
                        Position = new Vector2(256, 192),
                        StartTime = 7000,
                        EndTime = 9000
                    }
                }
            },
            PassCondition = checkSomeHit
        });

        [Test]
        public void TestClassicHiddenSliderSettings()
        {
            var hidden = new OsuModHidden();

            AddStep("enable approach circles only", () => hidden.OnlyFadeApproachCircles.Value = true);
            AddStep("enable classic sliders", () => hidden.ClassicHiddenSliders.Value = true);
            AddAssert("only classic sliders enabled", () => hidden.ClassicHiddenSliders.Value && !hidden.OnlyFadeApproachCircles.Value);
            AddStep("enable approach circles only", () => hidden.OnlyFadeApproachCircles.Value = true);
            AddAssert("only approach circles enabled", () => hidden.OnlyFadeApproachCircles.Value && !hidden.ClassicHiddenSliders.Value);
            AddStep("disable approach circles only", () => hidden.OnlyFadeApproachCircles.Value = false);
            AddAssert("default hidden settings", () => hidden.UsesDefaultConfiguration);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TestClassicHiddenSliderFinalSpan(int repeatCount) => CreateModTest(new ModTestData
        {
            Mod = new OsuModHidden { ClassicHiddenSliders = { Value = true } },
            CreateBeatmap = () => new Beatmap
            {
                HitObjects = new List<HitObject>
                {
                    new Slider
                    {
                        StartTime = 1000,
                        Position = new Vector2(100, 192),
                        RepeatCount = repeatCount,
                        TickDistanceMultiplier = 0.25,
                        Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(240, 0) }),
                    },
                },
            },
            PassCondition = () =>
            {
                var slider = Player.ChildrenOfType<DrawableSlider>().FirstOrDefault(s => s.HitObject != null);
                if (slider?.SliderBody == null || slider.ClassicSliderEnd == null || !slider.HeadCircle.IsHit)
                    return false;

                double time = Player.GameplayClockContainer.CurrentTime;
                var ticks = slider.NestedHitObjects.OfType<DrawableSliderTick>().Where(tick => ((SliderTick)tick.HitObject).SpanIndex == repeatCount).ToArray();

                return time < slider.HitObject.EndTime
                       && ticks.Any(tick => tick.Judged && !tick.IsPresent)
                       && ticks.Any(tick => tick.HitObject.StartTime > time && tick.Alpha == 1)
                       && slider.HeadCircle.IsPresent && slider.HeadCircle.LifetimeEnd == slider.HitObject.EndTime
                       && slider.HeadCircle.CirclePiece.Drawable.IsPresent
                       && slider.ClassicSliderEnd.Drawable.IsPresent && slider.ClassicSliderEnd.Alpha == 1
                       && slider.ClassicSliderEnd.Position == slider.HitObject.Path.PositionAt(1)
                       && slider.TailCircle.CirclePiece?.Alpha == 0
                       && slider.NestedHitObjects.OfType<DrawableSliderRepeat>().All(repeat => repeat.CirclePiece.Alpha == 0)
                       && slider.Body.Alpha == 1 && slider.SliderBody.SnakedStart == 0 && slider.SliderBody.SnakedEnd == 1;
            },
        });

        private bool checkSomeHit() => Player.ScoreProcessor.JudgedHits >= 4;

        private bool objectWithIncreasedVisibilityHasIndex(int index)
            => Player.GameplayState.Mods.OfType<TestOsuModHidden>().Single().FirstObject == Player.GameplayState.Beatmap.HitObjects[index];

        private class TestOsuModHidden : OsuModHidden
        {
            public new HitObject? FirstObject => base.FirstObject;
        }
    }
}
