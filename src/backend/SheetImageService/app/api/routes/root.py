"""
Root endpoint router.

Provides basic service information and navigation to API documentation.
"""

from fastapi import APIRouter, status
from fastapi.responses import JSONResponse

from app.core.config import settings


router = APIRouter()


@router.get("/", include_in_schema=False)
async def root():
    """
    Root endpoint - provides service information.
    
    Returns:
        Service metadata with links to documentation and health check
    """
    return JSONResponse(
        status_code=status.HTTP_200_OK,
        content={
            "service": "SheetImageService",
            "version": settings.processor_version,
            "api_version": "v1",
            "docs": "/docs",
            "health": "/api/v1/health",
            "ready": "/api/v1/ready",
            "metrics": "/api/v1/metrics"
        }
    )
