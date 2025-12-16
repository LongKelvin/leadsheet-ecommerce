"""
FastAPI application entry point for SheetImageService.

Clean application setup with modular router registration.
Follows clean architecture principles with separated concerns.
"""

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from app.core.config import settings
from app.core.logging import configure_logging
from app.core.lifespan import lifespan
from app.api.routes import root
from app.api.v1.api import api_router


# Configure logging
logger = configure_logging()

# Create FastAPI application
app = FastAPI(
    title="Sheet Image Service",
    description="PDF processing microservice for generating leadsheet thumbnails and previews",
    version=settings.processor_version,
    lifespan=lifespan
)

# Add CORS middleware
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # Configure appropriately for production
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Register API routers
app.include_router(root.router)  # Root endpoint (unversioned)
app.include_router(api_router, prefix="/api/v1")  # API v1 endpoints


if __name__ == "__main__":
    import uvicorn
    
    uvicorn.run(
        "app.main:app",
        host="0.0.0.0",
        port=settings.api_port,
        log_level=settings.log_level.lower(),
        reload=True  # Enable auto-reload for development
    )
