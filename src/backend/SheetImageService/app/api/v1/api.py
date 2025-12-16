"""
API v1 router aggregator.

Combines all v1 endpoints into a single router for registration in main app.
"""

from fastapi import APIRouter

from app.api.v1 import health, monitoring


# Create v1 API router
api_router = APIRouter()

# Include all v1 sub-routers
api_router.include_router(health.router, tags=["Health"])
api_router.include_router(monitoring.router, tags=["Monitoring"])
