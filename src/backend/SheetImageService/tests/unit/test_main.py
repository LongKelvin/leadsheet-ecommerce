"""
Unit tests for FastAPI main application
"""

import pytest
import asyncio
from unittest.mock import Mock, patch, AsyncMock
from fastapi.testclient import TestClient
from app.main import app
from app.core.lifespan import lifespan
from app.core.config import settings


class TestMainApplication:
    """Test cases for FastAPI main application."""

    @pytest.fixture
    def client(self):
        """Create test client."""
        return TestClient(app)

    def test_root_endpoint(self, client):
        """Test root endpoint."""
        response = client.get("/")
        
        assert response.status_code == 200
        data = response.json()
        
        assert data["service"] == "SheetImageService"
        assert data["version"] == settings.processor_version
        assert data["api_version"] == "v1"
        assert data["docs"] == "/docs"
        assert data["health"] == "/api/v1/health"
        assert data["ready"] == "/api/v1/ready"
        assert data["metrics"] == "/api/v1/metrics"

    def test_health_endpoint_success(self, client):
        """Test health endpoint when all services are healthy."""
        # Mock the global consumer to be available
        with patch('app.main.consumer') as mock_consumer:
            # Setup mock consumer with all dependencies
            mock_consumer.connection.is_closed = False
            mock_consumer.publisher.health_check = AsyncMock(return_value=True)
            mock_consumer.storage.check_connection = AsyncMock(return_value=True)
            
            response = client.get("/api/v1/health")
            
            assert response.status_code == 200
            data = response.json()
            
            assert data["status"] == "healthy"
            assert data["service"] == "SheetImageService"
            assert data["version"] == settings.processor_version
            assert "checks" in data
            assert data["checks"]["rabbitmq_consumer"] == "healthy"
            assert data["checks"]["rabbitmq_publisher"] == "healthy"
            assert data["checks"]["minio_storage"] == "healthy"

    def test_health_endpoint_unhealthy(self, client):
        """Test health endpoint when consumer is not available."""
        with patch('app.main.consumer', None):
            response = client.get("/api/v1/health")
            
            assert response.status_code == 503
            data = response.json()
            
            assert data["status"] == "unhealthy"
            assert data["checks"]["rabbitmq_consumer"] == "not_started"
            assert data["checks"]["rabbitmq_publisher"] == "not_started"
            assert data["checks"]["minio_storage"] == "not_started"

    def test_ready_endpoint_ready(self, client):
        """Test Kubernetes readiness endpoint when service is ready."""
        with patch('app.main.consumer') as mock_consumer:
            mock_consumer.connection.is_closed = False
            
            response = client.get("/api/v1/ready")
            
            assert response.status_code == 200
            data = response.json()
            
            assert data["status"] == "ready"
            assert data["service"] == "SheetImageService"

    def test_ready_endpoint_not_ready(self, client):
        """Test readiness endpoint when service is not ready."""
        with patch('app.main.consumer', None):
            response = client.get("/api/v1/ready")
            
            assert response.status_code == 503
            data = response.json()
            
            assert data["status"] == "not_ready"
            assert data["service"] == "SheetImageService"

    def test_metrics_endpoint(self, client):
        """Test metrics endpoint."""
        response = client.get("/api/v1/metrics")
        
        assert response.status_code == 200
        data = response.json()
        
        assert data["service"] == "SheetImageService"
        assert data["version"] == settings.processor_version
        assert "uptime" in data

    def test_docs_endpoint(self, client):
        """Test that docs endpoint is accessible."""
        response = client.get("/docs")
        
        assert response.status_code == 200
        assert "text/html" in response.headers["content-type"]

    def test_openapi_endpoint(self, client):
        """Test OpenAPI schema endpoint."""
        response = client.get("/openapi.json")
        
        assert response.status_code == 200
        schema = response.json()
        
        assert schema["info"]["title"] == "Sheet Image Service"
        assert schema["info"]["version"] == settings.processor_version

    @pytest.mark.asyncio
    async def test_lifespan_startup_success(self):
        """Test successful application startup."""
        mock_app = Mock()
        
        with patch('app.main.consumer') as mock_consumer:
            mock_consumer.connect = AsyncMock()
            mock_consumer.start_consuming = AsyncMock()
            
            # Test startup
            async with lifespan(mock_app):
                pass
            
            # Verify consumer was started
            mock_consumer.connect.assert_called_once()
            mock_consumer.start_consuming.assert_called_once()

    @pytest.mark.asyncio
    async def test_lifespan_startup_failure(self):
        """Test application startup failure."""
        mock_app = Mock()
        
        with patch('app.main.consumer') as mock_consumer:
            mock_consumer.connect = AsyncMock(side_effect=Exception("Connection failed"))
            
            # Startup should handle error gracefully
            try:
                async with lifespan(mock_app):
                    pass
            except Exception:
                # Should not propagate startup errors
                pytest.fail("Lifespan should handle startup errors gracefully")

    @pytest.mark.asyncio
    async def test_lifespan_shutdown_success(self):
        """Test successful application shutdown."""
        mock_app = Mock()
        
        with patch('app.main.consumer') as mock_consumer:
            mock_consumer.connect = AsyncMock()
            mock_consumer.start_consuming = AsyncMock()
            mock_consumer.disconnect = AsyncMock()
            
            async with lifespan(mock_app):
                pass
            
            # Verify consumer was properly shutdown
            mock_consumer.disconnect.assert_called_once()

    @pytest.mark.asyncio
    async def test_lifespan_shutdown_failure(self):
        """Test application shutdown failure handling."""
        mock_app = Mock()
        
        with patch('app.main.consumer') as mock_consumer:
            mock_consumer.connect = AsyncMock()
            mock_consumer.start_consuming = AsyncMock()
            mock_consumer.disconnect = AsyncMock(side_effect=Exception("Disconnect failed"))
            
            # Shutdown should handle errors gracefully
            try:
                async with lifespan(mock_app):
                    pass
            except Exception:
                # Should not propagate shutdown errors
                pytest.fail("Lifespan should handle shutdown errors gracefully")

    def test_cors_configuration(self, client):
        """Test CORS configuration."""
        response = client.options("/api/v1/health")
        
        # Should handle OPTIONS request for CORS preflight
        assert response.status_code in [200, 204]

    def test_404_endpoint(self, client):
        """Test 404 handling for non-existent endpoints."""
        response = client.get("/nonexistent")
        
        assert response.status_code == 404

    def test_app_configuration(self):
        """Test FastAPI app configuration."""
        assert app.title == "Sheet Image Service"
        assert app.version == settings.processor_version
        assert app.description == "PDF processing microservice for generating leadsheet thumbnails and previews"