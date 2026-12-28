"""Typed TOML configuration for recordings and processing."""

from __future__ import annotations

from typing import Literal, Self

from pydantic import Field, field_validator, model_validator

from src.models.base import FrozenModel
from src.utils.constants import (
    CLIP_PATTERN,
    DETECTOR_FIELD,
    MIN_CAMERAS,
    VIDEOS_FIELD,
)
from src.utils.messages import (
    DUPLICATE_NAME,
    EMPTY_VIDEO_PATH,
    FBX_REQUIRES_MEDIAPIPE,
)


class Animation(FrozenModel):
    """Define synchronized video paths in calibration-camera order."""

    name: str = Field(pattern=CLIP_PATTERN)
    videos: list[str] = Field(min_length=MIN_CAMERAS)

    @field_validator(VIDEOS_FIELD)
    @classmethod
    def verify_paths(cls, values: list[str]) -> list[str]:
        """Reject blank input paths.

        :param values: Configured video paths.
        :type values: list[str]
        :return: Validated paths.
        :rtype: list[str]
        """
        if any(not value.strip() for value in values):
            raise ValueError(EMPTY_VIDEO_PATH)
        return values


class CaptureConfig(FrozenModel):
    """Define calibration and RTMPose tracker settings."""

    calibration: str = Field(min_length=1)
    detector: Literal["rtmpose"]
    rtmpose_model_name: str = Field(min_length=1)
    confidence_threshold: float = Field(ge=0, le=1)


class MediaPipeCaptureConfig(FrozenModel):
    """Define calibration and the MediaPipe settings required for FBX."""

    calibration: str = Field(min_length=1)
    detector: Literal["mediapipe"]
    mediapipe_model_complexity: Literal["lite", "full", "heavy"]
    mediapipe_detection_confidence: float = Field(ge=0, le=1)
    mediapipe_tracking_confidence: float = Field(ge=0, le=1)
    mediapipe_presence_confidence: float = Field(ge=0, le=1)


type Capture = CaptureConfig | MediaPipeCaptureConfig
type RestPose = Literal["tpose", "apose"]


class FbxConfig(FrozenModel):
    """Select Blender and the armature rest pose for the FBX export."""

    blender_executable: str = Field(min_length=1)
    rest_pose: RestPose


class OutputConfig(FrozenModel):
    """Configure the destination for independent FreeMoCap recordings."""

    directory: str = Field(min_length=1)
    fbx: FbxConfig | None = None


class ProcessingConfig(FrozenModel):
    """Configure time limits, output replacement and error handling."""

    timeout_seconds: float = Field(gt=0, allow_inf_nan=False)
    overwrite: bool = Field(strict=True)
    continue_on_error: bool = Field(strict=True)


class BatchConfig(FrozenModel):
    """Describe the complete multi-animation batch."""

    capture: CaptureConfig | MediaPipeCaptureConfig = Field(
        discriminator=DETECTOR_FIELD
    )
    output: OutputConfig
    processing: ProcessingConfig
    animations: list[Animation] = Field(min_length=1)
    only: list[str] | None = Field(default=None, min_length=1)

    @model_validator(mode="after")
    def verify_names(self: Self) -> Self:
        """Require one unique output subdirectory per animation.

        :return: The validated batch configuration.
        :rtype: Self
        """
        names: set[str] = set()
        for animation in self.animations:
            if animation.name in names:
                raise ValueError(DUPLICATE_NAME.format(name=animation.name))
            names.add(animation.name)
        if self.output.fbx is not None and not isinstance(
            self.capture, MediaPipeCaptureConfig
        ):
            raise ValueError(FBX_REQUIRES_MEDIAPIPE)
        return self
