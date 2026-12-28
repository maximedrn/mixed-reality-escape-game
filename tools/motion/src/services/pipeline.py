"""Orchestrate the ordered offline pipeline in an isolated workspace."""

from json import dumps, loads
from os import environ
from pathlib import Path
from subprocess import STDOUT, CompletedProcess, list2cmdline, run
from sys import executable
from typing import Final, NamedTuple

from src.config.pipeline import load_parameters, ordered_steps
from src.config.runtime import PROFILE
from src.config.settings import load_config, project_path
from src.models.pipeline import Gallery, Pipeline, Stage

CONTACTS: Final = "MonsterContacts.blend"
TRACE: Final = "--trace"
LOGS: Final = "logs"
ONE: Final = "1"
BOOT: Final = Path(__file__).with_name("blender.py")
MODEL: Final = Path("Assets/_Game/Art/Models/Monster/Monster.fbx")


class Job(NamedTuple):
    """One dedicated interpreter, worker module and positional arguments."""

    module: str
    arguments: tuple[Path | str, ...]
    blender: bool = True
    scene: Path | None = None


def jobs(file: Path, config: Pipeline) -> dict[Stage, tuple[Job, ...]]:
    """Build the stage graph without touching input files.

    :param file: Absolute pipeline file.
    :type file: Path
    :param config: Parsed project paths.
    :type config: Pipeline
    :return: Jobs for each stage.
    :rtype: dict[Stage, tuple[Job, ...]]
    """
    work: Path = project_path(file, config.workspace)
    raw: Path = project_path(file, config.raw)
    model: Path = project_path(file, config.unity) / MODEL
    takes: Path = work / "takes"
    clean: Path = work / "corrected"
    target: Path = work / "retargeted"
    rig: Path = target / "MonsterRetargeted.blend"
    initial: Path = work / "poses"
    controls: Path = initial / "ik"
    poses: Path = project_path(file, config.poses) if config.poses else initial
    out: Path = work / "directed"
    final: Path = out / CONTACTS
    cache: Path = work / "evaluated"
    gallery: Path = project_path(file, config.settings.gallery)
    viewer: Gallery = load_config(gallery, Gallery)
    names: tuple[str, ...] = ("--take", *config.takes) if config.takes else ()
    return {
        Stage.CLEANING: (
            Job("cleaning.clean", (raw, clean, TRACE, takes, *names)),
            Job("cleaning.validate", (clean,)),
        ),
        Stage.RETARGETING: (
            Job(
                "retargeting.retarget",
                (clean, model, target, TRACE, takes, *names),
            ),
            Job("retargeting.validate", (target, model)),
            Job("evidence.render", (work,), scene=rig),
        ),
        Stage.RIGGING: (
            Job("rigging.contacts", (controls,), scene=rig),
            Job(
                "rigging.validate",
                (controls, takes),
                scene=controls / CONTACTS,
            ),
        ),
        Stage.SAMPLING: (Job("sampling.sources", (initial, model)),),
        Stage.DIRECTION: (Job("direction.direct", (poses, out), False),),
        Stage.BAKING: (Job("baking.bake", (poses, out)),),
        Stage.EXPORT: (
            Job("export.attacks", (out,), scene=final),
            Job(
                "export.contacts", (out / "MonsterOpenings.fbx",), scene=final
            ),
        ),
        Stage.VALIDATION: (
            Job("sampling.poses", (out, cache)),
            Job("validation.verify", (poses, out, cache), False),
            Job("validation.contacts", (out,), scene=final),
        ),
        Stage.GALLERY: (
            Job(
                "gallery.assemble",
                (
                    cache,
                    out,
                    project_path(gallery, viewer.labels),
                    project_path(gallery, viewer.template),
                    project_path(gallery, viewer.bundle),
                    project_path(gallery, viewer.licence),
                ),
                False,
            ),
        ),
    }


def command(job: Job, blender: Path) -> list[str]:
    """Choose the worker interpreter without invoking a shell.

    :param job: Worker invocation.
    :type job: Job
    :param blender: Blender executable.
    :type blender: Path
    :return: Argument vector, including the module name.
    :rtype: list[str]
    """
    module: str = f"src.{job.module}"
    args: list[str]
    if job.blender:
        args = [
            str(blender),
            "-b",
            "--factory-startup",
            "--python-exit-code",
            ONE,
        ]
        if job.scene:
            args.append(str(job.scene))
        args.extend(("-P", str(BOOT), "--", module))
    else:
        args = [executable, "-m", module]
    return [*args, *map(str, job.arguments)]


def check_inputs(
    file: Path, config: Pipeline, selected: tuple[Stage, ...]
) -> None:
    """Check input isolation and capture selection before launching Blender.

    :param file: Project file.
    :type file: Path
    :param config: Parsed settings.
    :type config: Pipeline
    :param selected: Stages to execute.
    :type selected: tuple[Stage, ...]
    :return: No return value.
    :rtype: None
    """
    work: Path = project_path(file, config.workspace)
    unity: Path = project_path(file, config.unity)
    raw: Path = project_path(file, config.raw)
    if config.poses and any(
        stage in selected for stage in (Stage.RIGGING, Stage.SAMPLING)
    ):
        raise ValueError("Remove poses to rebuild the input library.")
    protected: list[Path] = [raw, unity]
    if config.poses:
        protected.append(project_path(file, config.poses))
    if any(
        work.is_relative_to(p) or p.is_relative_to(work) for p in protected
    ):
        raise ValueError("Workspace and input directories must be separate.")
    if Stage.CLEANING in selected:
        available: set[str] = {p.stem for p in raw.glob("*/3d_models/*.fbx")}
        missing: list[str] = sorted(set(config.takes) - available)
        if not available or missing:
            raise ValueError(f"Missing captures in {raw}: {missing}")


def execute(
    job: Job, args: list[str], work: Path, unity: Path, env: dict[str, str]
) -> None:
    """Capture one process log and interrupt the chain on failure.

    :param job: Scheduled worker.
    :type job: Job
    :param args: Command line without a shell.
    :type args: list[str]
    :param work: Output root.
    :type work: Path
    :param unity: Project directory with the source model.
    :type unity: Path
    :param env: Worker parameters and system environment.
    :type env: dict[str, str]
    :return: No return value.
    :rtype: None
    """
    logs: Path = work / LOGS
    logs.mkdir(exist_ok=True, parents=True)
    log: Path = logs / f"{job.module}.log"
    with log.open("wb") as stream:
        result: CompletedProcess[bytes] = run(
            args,
            cwd=unity,
            env=env,
            stdout=stream,
            stderr=STDOUT,
            check=False,
        )
    if result.returncode:
        raise RuntimeError(f"{job.module} failed. See {log}")


def run_pipeline(
    file: Path, stages: tuple[Stage, ...] = (), plan: bool = False
) -> None:
    """Validate profiles, then run each operation and capture its output.

    :param file: Pipeline file.
    :type file: Path
    :param stages: Ordered override for the configured steps.
    :type stages: tuple[Stage, ...]
    :param plan: Print commands without starting the workers.
    :type plan: bool
    :return: No return value.
    :rtype: None
    """
    config: Pipeline = load_config(file, Pipeline)
    selected: tuple[Stage, ...] = ordered_steps(stages or config.steps)
    settings: str = load_parameters(file, config)
    work: Path = project_path(file, config.workspace)
    unity: Path = project_path(file, config.unity)
    blender: Path = project_path(file, config.blender)
    check_inputs(file, config, selected)
    graph: dict[Stage, tuple[Job, ...]] = jobs(file, config)
    env: dict[str, str] = dict(environ)
    env.update(PYTHONUTF8=ONE, OPENBLAS_NUM_THREADS=ONE)
    env[PROFILE] = settings
    env["PYTHONPATH"] = str(BOOT.resolve().parents[2])
    for step in selected:
        print(step.value, flush=True)
        for job in graph[step]:
            args: list[str] = command(job, blender)
            if plan:
                print(list2cmdline(args))
                continue
            execute(job, args, work, unity, env)
        if not plan:
            record: dict[str, object] = {
                "settings": loads(settings),
                "stage": step.value,
            }
            (work / LOGS / f"{step.value}.json").write_text(
                dumps(record, indent=2), encoding="utf-8"
            )
