"""Shared numeric ranges for runtime contacts and Blender trials."""

from typing import Self

from pydantic import Field, PositiveFloat, model_validator

from src.models.base import FrozenModel
from src.models.pipeline import QUARTER_TURN


class Reach(FrozenModel):
    """Contact parameters for reach."""

    crouch: PositiveFloat
    knee_turn: PositiveFloat = Field(lt=QUARTER_TURN)
    wrist_roll: PositiveFloat = Field(lt=QUARTER_TURN)
    setback: PositiveFloat = Field(lt=1.0)
    spine_bend: PositiveFloat
    straighten: PositiveFloat
    spine_speed: PositiveFloat
    head_radius: PositiveFloat
    top_thickness: PositiveFloat
    anticipation: PositiveFloat = Field(lt=1.0)
    stance: PositiveFloat
    stance_slack: PositiveFloat
    approach: PositiveFloat
    min_grip: PositiveFloat
    max_grip: PositiveFloat
    hinge: PositiveFloat
    lid_lift: PositiveFloat
    slide: PositiveFloat = Field(lt=1.0)
    handle_height: PositiveFloat = Field(lt=1.0)
    handle_inset: PositiveFloat = Field(lt=1.0)
    panel_depth: PositiveFloat = Field(lt=1.0)


class Table(FrozenModel):
    """Contact parameters for table."""

    start_progress: PositiveFloat = Field(lt=1.0)
    plant_progress: PositiveFloat = Field(lt=1.0)
    lift_progress: PositiveFloat = Field(lt=1.0)
    release_progress: PositiveFloat = Field(lt=1.0)
    max_table_dip: PositiveFloat
    table_turn: PositiveFloat = Field(lt=QUARTER_TURN)
    table_stance: PositiveFloat
    table_space: PositiveFloat
    table_clearance: PositiveFloat


class Attacks(FrozenModel):
    """Contact parameters for attacks."""

    strike_start: PositiveFloat = Field(lt=1.0)
    strike_end: PositiveFloat = Field(lt=1.0)
    neck_offset: PositiveFloat
    neck_radius: PositiveFloat


class Handles(FrozenModel):
    """Contact parameters for handles."""

    grip_start: PositiveFloat = Field(lt=1.0)
    grip_end: PositiveFloat = Field(lt=1.0)
    grip_radius: PositiveFloat
    grip_gap: PositiveFloat
    lid_grip: PositiveFloat = Field(lt=1.0)
    lid_raised: PositiveFloat = Field(lt=1.0)
    lid_rest: PositiveFloat = Field(lt=1.0)


class Passage(FrozenModel):
    """Contact parameters for passage."""

    door_height: PositiveFloat
    door_width: PositiveFloat
    door_margin: PositiveFloat
    door_bend: PositiveFloat
    door_approach: PositiveFloat


class Trials(FrozenModel):
    """World-space heights to sample on the final rig."""

    tables: tuple[PositiveFloat, ...] = Field(min_length=1)
    barrels: tuple[PositiveFloat, ...] = Field(min_length=1)
    handles: tuple[PositiveFloat, ...] = Field(min_length=1)
    headsets: tuple[PositiveFloat, ...] = Field(min_length=1)
    lintels: tuple[PositiveFloat, ...] = Field(min_length=1)
    tolerance: PositiveFloat
    foot_drift: PositiveFloat


class Contacts(FrozenModel):
    """Validated phase ownership for every contact family."""

    reach: Reach
    table: Table
    attacks: Attacks
    handles: Handles
    passage: Passage
    trials: Trials

    @model_validator(mode="after")
    def check_ranges(self) -> Self:
        """Reject contradictory approach, support and release windows.

        :return: Consistent body and grip limits.
        :rtype: Self
        :raises ValueError: If a contact would release before planting.
        """
        table: Table = self.table
        grips: Handles = self.handles
        body: Reach = self.reach
        if not (
            table.start_progress
            < table.plant_progress
            < table.lift_progress
            < table.release_progress
            and self.attacks.strike_start < self.attacks.strike_end
            and grips.grip_start < grips.grip_end
            and grips.lid_grip < grips.lid_raised
            and body.min_grip < body.max_grip
            and body.stance_slack < body.stance < body.approach
        ):
            raise ValueError("Inconsistent IK intervals")
        return self
