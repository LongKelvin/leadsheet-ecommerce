"""
Unit tests for PDF processor functionality
"""

import pytest
import asyncio
from unittest.mock import Mock, patch, AsyncMock
from uuid import UUID
import tempfile
import os
from app.services.pdf_processor import PDFProcessor, PDFProcessingError


class TestPDFProcessor:
    """Test cases for PDF processor."""

    @pytest.fixture
    def pdf_processor(self, test_settings):
        """Create PDF processor instance for testing."""
        with patch('app.services.pdf_processor.settings', test_settings):
            return PDFProcessor()

    @pytest.mark.asyncio
    async def test_process_leadsheet_success(self, pdf_processor, sample_pdf_bytes):
        """Test successful PDF processing."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('fitz.open') as mock_fitz:
            # Mock PyMuPDF document
            mock_doc = Mock()
            mock_doc.page_count = 3
            
            # Mock pages
            mock_pages = []
            for i in range(3):
                mock_page = Mock()
                mock_page.get_pixmap.return_value.tobytes.return_value = f"mock_image_data_{i}".encode()
                mock_pages.append(mock_page)
            
            mock_doc.__getitem__ = lambda self, index: mock_pages[index]
            mock_doc.__iter__ = lambda self: iter(mock_pages)
            mock_fitz.return_value.__enter__.return_value = mock_doc
            
            # Execute processing
            result = await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes)
            
            # Verify results
            assert "thumbnail" in result
            assert "previews" in result
            assert len(result["previews"]) == 3
            assert result["thumbnail"] == b"mock_image_data_0"
            assert result["previews"][0] == b"mock_image_data_0"
            assert result["previews"][1] == b"mock_image_data_1"
            assert result["previews"][2] == b"mock_image_data_2"

    @pytest.mark.asyncio
    async def test_process_leadsheet_single_page(self, pdf_processor, sample_pdf_bytes):
        """Test processing PDF with single page."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('fitz.open') as mock_fitz:
            # Mock single page document
            mock_doc = Mock()
            mock_doc.page_count = 1
            
            mock_page = Mock()
            mock_page.get_pixmap.return_value.tobytes.return_value = b"single_page_data"
            
            mock_doc.__getitem__ = lambda self, index: mock_page
            mock_doc.__iter__ = lambda self: iter([mock_page])
            mock_fitz.return_value.__enter__.return_value = mock_doc
            
            # Execute processing
            result = await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes)
            
            # Verify results
            assert result["thumbnail"] == b"single_page_data"
            assert len(result["previews"]) == 1
            assert result["previews"][0] == b"single_page_data"

    @pytest.mark.asyncio
    async def test_process_leadsheet_invalid_pdf(self, pdf_processor):
        """Test processing invalid PDF data."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        invalid_pdf_data = b"not_a_pdf_file"
        
        with patch('fitz.open') as mock_fitz:
            mock_fitz.side_effect = Exception("Invalid PDF")
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, invalid_pdf_data)
            
            assert "Failed to process PDF" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_process_leadsheet_empty_pdf(self, pdf_processor):
        """Test processing empty PDF."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('fitz.open') as mock_fitz:
            # Mock empty document
            mock_doc = Mock()
            mock_doc.page_count = 0
            mock_fitz.return_value.__enter__.return_value = mock_doc
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, b"empty_pdf")
            
            assert "PDF contains no pages" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_process_leadsheet_thumbnail_generation_error(self, pdf_processor, sample_pdf_bytes):
        """Test handling thumbnail generation error."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('fitz.open') as mock_fitz:
            mock_doc = Mock()
            mock_doc.page_count = 1
            
            mock_page = Mock()
            mock_page.get_pixmap.side_effect = Exception("Thumbnail generation failed")
            
            mock_doc.__getitem__ = lambda self, index: mock_page
            mock_fitz.return_value.__enter__.return_value = mock_doc
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes)
            
            assert "Failed to generate thumbnail" in str(exc_info.value)

    def test_pdf_processor_settings(self, pdf_processor, test_settings):
        """Test PDF processor initialization with settings."""
        assert pdf_processor.thumbnail_size == test_settings.thumbnail_size
        assert pdf_processor.preview_pages == test_settings.preview_pages

    @pytest.mark.asyncio
    async def test_process_leadsheet_many_pages(self, pdf_processor):
        """Test processing PDF with many pages (should limit to preview_pages)."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('fitz.open') as mock_fitz:
            # Mock document with 10 pages
            mock_doc = Mock()
            mock_doc.page_count = 10
            
            mock_pages = []
            for i in range(10):
                mock_page = Mock()
                mock_page.get_pixmap.return_value.tobytes.return_value = f"page_{i}_data".encode()
                mock_pages.append(mock_page)
            
            mock_doc.__getitem__ = lambda self, index: mock_pages[index]
            mock_doc.__iter__ = lambda self: iter(mock_pages)
            mock_fitz.return_value.__enter__.return_value = mock_doc
            
            # Execute processing
            result = await pdf_processor.process_leadsheet(leadsheet_id, b"large_pdf")
            
            # Should only process preview_pages (3) pages
            assert len(result["previews"]) == 3
            assert result["thumbnail"] == b"page_0_data"
            assert result["previews"][0] == b"page_0_data"
            assert result["previews"][1] == b"page_1_data"
            assert result["previews"][2] == b"page_2_data"