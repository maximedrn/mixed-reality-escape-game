"""Expose the same CLI when invoked with Python's module option."""

from mocap_retarget.cli import main
from mocap_retarget.utils.constants import MAIN_MODULE

if __name__ == MAIN_MODULE:
    main()
