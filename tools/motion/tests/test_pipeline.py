"""Exercise the CLI profiles without launching Blender or touching the game."""

from contextlib import redirect_stdout
from io import StringIO
from json import loads
from os import environ
from pathlib import Path
from tempfile import TemporaryDirectory
from typing import Final
from unittest import TestCase
from unittest.mock import patch

from src.config.pipeline import load_parameters, ordered_steps
from src.config.runtime import PROFILE, finger_angles, settings
from src.config.settings import load_config, project_path
from src.models.ik import Contacts
from src.models.pipeline import Cleaning, Direction, Pipeline, Stage
from src.services.contacts import replace_number
from src.services.pipeline import (
    Job,
    check_inputs,
    command,
    jobs,
    run_pipeline,
)

PROFILES: Final = (
    Path(__file__).resolve().parents[3]
    / "assets/motion/monster/animation/capture/pipeline"
)
RAW: Final = PROFILES / "pipeline.toml"
FAST: Final = PROFILES / "from-poses.toml"
DIRECTION: Final = PROFILES / "direction.toml"

RELEASE: Final = "release"
WORKSPACE: Final = "workspace"
TAKES: Final = "takes"
WALK: Final = "walk_1"
NECK_OFFSET: Final = 0.12


class PipelineTests(TestCase):
    """Cover both supported entry points and the worker boundary."""

    def test_reach_profile(self) -> None:
        """Reject contradictory hand windows before touching Unity.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(FAST, Pipeline)
        profile: Contacts = load_config(
            project_path(FAST, config.settings.ik), Contacts
        )
        invalid: dict[str, float] = profile.table.model_dump()
        invalid["lift_progress"] = profile.table.plant_progress
        with self.assertRaises(ValueError):
            Contacts.model_validate({**profile.model_dump(), "table": invalid})
        child: Job = jobs(FAST, config)[Stage.VALIDATION][-1]
        self.assertEqual(child.module, "validation.contacts")
        self.assertIsNotNone(child.scene)

    def test_publish_contact(self) -> None:
        """Preserve comments and reject accidental edits outside the group.

        :return: No return value.
        :rtype: None
        """
        group: str = "contact"
        key: str = "neck_offset"
        source: str = (
            '      "contact": {\n'
            "        // Below headset\n"
            '        "neckOffset": 0.10,\n'
            '        "gripRadius": 0.035\n'
            '      },\n      "neckOffset": 0.20'
        )
        changed: str = replace_number(source, group, key, NECK_OFFSET)
        self.assertEqual(changed, source.replace("0.10", "0.12"))
        self.assertEqual(replace_number(source, group, key, 0.1), source)
        with self.assertRaises(ValueError):
            replace_number(source + source, group, key, NECK_OFFSET)

    def test_graph(self) -> None:
        """Keep the raw flow connected all the way to the gallery.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(RAW, Pipeline)
        graph: dict[Stage, tuple[Job, ...]] = jobs(RAW, config)
        self.assertEqual(config.steps, tuple(graph))
        self.assertEqual(ordered_steps(config.steps), tuple(Stage))
        root: Path = project_path(RAW, config.workspace)
        sample: Job = graph[Stage.SAMPLING][0]
        direct: Job = graph[Stage.DIRECTION][0]
        self.assertEqual(sample.arguments[0], direct.arguments[0])
        self.assertEqual(direct.arguments[1], root / "directed")
        self.assertEqual(config.steps[-1], Stage.GALLERY)

    def test_cached_poses(self) -> None:
        """Point both analysis and export at the same immutable input.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(FAST, Pipeline)
        graph: dict[Stage, tuple[Job, ...]] = jobs(FAST, config)
        inputs: set[Path | str] = {
            graph[step][0].arguments[0]
            for step in (Stage.DIRECTION, Stage.BAKING)
        }
        self.assertEqual(len(inputs), 1)
        self.assertIsNotNone(config.poses)
        self.assertNotIn(Stage.CLEANING, config.steps)
        with self.assertRaises(ValueError):
            check_inputs(FAST, config, (Stage.SAMPLING,))

    def test_worker_settings(self) -> None:
        """Resolve profiles and order the five finger chains anatomically.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(FAST, Pipeline)
        payload: str = load_parameters(FAST, config)
        direction: Direction = load_config(DIRECTION, Direction)
        with patch.dict(environ, {PROFILE: payload}):
            self.assertEqual(finger_angles()[0], direction.fingers.thumb)
            self.assertEqual(finger_angles()[-1], direction.fingers.pinky)
            self.assertEqual(
                settings()[Stage.DIRECTION][RELEASE], direction.release
            )
        self.assertEqual(
            loads(payload)[Stage.DIRECTION]["lid_side"], direction.lid_side
        )

    def test_invalid_profiles(self) -> None:
        """Reject unknown keys, broken hysteresis and impossible release.

        :return: No return value.
        :rtype: None
        """
        source: dict[str, object] = load_config(
            DIRECTION, Direction
        ).model_dump()
        for change in ({RELEASE: 1.0}, {"lid_sdie": 1.0}, {"fingers": 1.0}):
            with self.assertRaises(ValueError):
                Direction.model_validate({**source, **change})
        cleaning: Cleaning = load_config(PROFILES / "cleaning.toml", Cleaning)
        with self.assertRaises(ValueError):
            Cleaning.model_validate(
                {
                    **cleaning.model_dump(),
                    "contact_exit": cleaning.contact_enter,
                }
            )

    def test_protect_inputs(self) -> None:
        """Never put generated files in the original captures.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(RAW, Pipeline)
        overlap: Pipeline = config.model_copy(update={WORKSPACE: config.raw})
        with self.assertRaises(ValueError):
            check_inputs(RAW, overlap, (Stage.DIRECTION,))

    def test_plan_and_order(self) -> None:
        """Preview commands without launching processes or writing logs.

        :return: No return value.
        :rtype: None
        """
        with patch("src.services.pipeline.run") as worker:
            with redirect_stdout(StringIO()) as output:
                run_pipeline(FAST, plan=True)
            worker.assert_not_called()
        self.assertIn("src.direction.direct", output.getvalue())
        for invalid in (
            (Stage.EXPORT, Stage.BAKING),
            (Stage.CLEANING, Stage.CLEANING),
        ):
            with self.assertRaises(ValueError):
                ordered_steps(invalid)

    def test_take_selection(self) -> None:
        """Preserve paths containing spaces as one argument to Blender.

        :return: No return value.
        :rtype: None
        """
        config: Pipeline = load_config(RAW, Pipeline)
        with TemporaryDirectory(prefix="motion test ") as temp:
            path: Path = Path(temp)
            item: Pipeline = config.model_copy(
                update={TAKES: (WALK,), WORKSPACE: path}
            )
            graph: dict[Stage, tuple[Job, ...]] = jobs(RAW, item)
            for stage in (Stage.CLEANING, Stage.RETARGETING):
                args: list[str] = command(graph[stage][0], config.blender)
                self.assertIn(str(path / TAKES), args)
                self.assertEqual(args[-2:], ["--take", WALK])
