"""
Monitoring endpoints for API v1.

Provides metrics and monitoring information for observability.
"""

from fastapi import APIRouter
from fastapi.responses import JSONResponse

from app.core.config import settings


router = APIRouter()


@router.get("/metrics")
async def metrics():
    """
    Metrics endpoint for monitoring.
    
    Returns basic service metrics. In production, this could be replaced
    with Prometheus metrics endpoint.
    
    Returns:
        Service metrics information
    """
    # TODO: Implement proper metrics with Prometheus client
    return JSONResponse(
        content={
            "service": "SheetImageService",
            "version": settings.processor_version,
            "uptime": "available_via_process_monitoring"
        }
    )
