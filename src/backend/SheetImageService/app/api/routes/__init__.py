"""
API routes package.

Contains all API endpoint routers organized by functionality.
"""

from app.api.routes import root, health, monitoring

__all__ = ["root", "health", "monitoring"]
