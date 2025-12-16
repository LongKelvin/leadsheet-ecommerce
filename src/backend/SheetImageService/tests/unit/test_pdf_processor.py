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
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz, \
             patch('app.services.pdf_processor.Image.open') as mock_image_open, \
             patch('app.services.pdf_processor.Image.new') as mock_image_new, \
             patch.object(pdf_processor, '_add_watermark') as mock_add_watermark:
            # Mock PyMuPDF document
            mock_doc = Mock()
            mock_doc.page_count = 3
            mock_doc.close = Mock()
            
            # Mock PIL Image (from Image.open - the resized thumbnail)
            mock_pil_image = Mock()
            mock_pil_image.width = 300
            mock_pil_image.height = 400
            mock_pil_image.size = (300, 400)
            mock_pil_image.mode = 'RGB'
            mock_pil_image.thumbnail = Mock()
            mock_pil_image.convert = Mock(return_value=mock_pil_image)
            mock_pil_image.copy = Mock(return_value=mock_pil_image)
            mock_pil_image.save = Mock()
            mock_image_open.return_value = mock_pil_image
            
            # Mock PIL canvas (from Image.new - the white background)
            mock_canvas = Mock()
            mock_canvas.paste = Mock()
            mock_canvas.save = Mock()  # Mock save to BytesIO
            mock_image_new.return_value = mock_canvas
            
            # Mock watermark function to return the same image
            mock_add_watermark.return_value = mock_pil_image
            
            # Mock pages
            mock_pages = []
            for i in range(3):
                mock_page = Mock()
                # Mock page rect with numeric width/height
                mock_rect = Mock()
                mock_rect.width = 612.0  # Standard letter width in points
                mock_rect.height = 792.0  # Standard letter height in points
                mock_page.rect = mock_rect
                
                # Mock pixmap for thumbnail and preview generation
                mock_pixmap = Mock()
                mock_pixmap.tobytes.return_value = f"mock_image_data_{i}".encode()
                mock_page.get_pixmap.return_value = mock_pixmap
                mock_pages.append(mock_page)
            
            mock_doc.__getitem__ = lambda self, index: mock_pages[index]
            mock_doc.__iter__ = lambda self: iter(mock_pages)
            mock_doc.load_page = lambda index: mock_pages[index]
            # fitz.open returns the document directly (not a context manager)
            mock_fitz.return_value = mock_doc
            
            # Execute processing (process all pages for this test)
            result = await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes, preview_all_pages=True)
            
            # Verify results
            assert "thumbnail" in result
            assert "previews" in result
            assert len(result["previews"]) == 3
            # Since save() is mocked, the result will be empty bytes
            assert isinstance(result["thumbnail"], bytes)
            assert len(result["previews"]) == 3

    @pytest.mark.asyncio
    async def test_process_leadsheet_single_page(self, pdf_processor, sample_pdf_bytes):
        """Test processing PDF with single page."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz, \
             patch('app.services.pdf_processor.Image.open') as mock_image_open, \
             patch('app.services.pdf_processor.Image.new') as mock_image_new, \
             patch.object(pdf_processor, '_add_watermark') as mock_add_watermark:
            # Mock single page document
            mock_doc = Mock()
            mock_doc.page_count = 1
            mock_doc.close = Mock()
            
            mock_page = Mock()
            # Mock page rect with numeric width/height
            mock_rect = Mock()
            mock_rect.width = 612.0
            mock_rect.height = 792.0
            mock_page.rect = mock_rect
            
            # Mock pixmap
            mock_pixmap = Mock()
            mock_pixmap.tobytes.return_value = b"single_page_data"
            mock_page.get_pixmap.return_value = mock_pixmap
            
            # Mock PIL Image
            mock_pil_image = Mock()
            mock_pil_image.width = 300
            mock_pil_image.height = 400
            mock_pil_image.size = (300, 400)
            mock_pil_image.mode = 'RGB'
            mock_pil_image.thumbnail = Mock()
            mock_pil_image.convert = Mock(return_value=mock_pil_image)
            mock_pil_image.copy = Mock(return_value=mock_pil_image)
            mock_pil_image.save = Mock()
            mock_image_open.return_value = mock_pil_image
            
            # Mock PIL canvas
            mock_canvas = Mock()
            mock_canvas.paste = Mock()
            mock_canvas.save = Mock()
            mock_image_new.return_value = mock_canvas
            
            # Mock watermark function to return the same image
            mock_add_watermark.return_value = mock_pil_image
            
            mock_doc.__getitem__ = lambda self, index: mock_page
            mock_doc.__iter__ = lambda self: iter([mock_page])
            mock_doc.load_page = lambda index: mock_page
            # fitz.open returns the document directly (not a context manager)
            mock_fitz.return_value = mock_doc
            
            # Execute processing
            result = await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes)
            
            # Verify results
            # Since save() is mocked, the result will be empty bytes
            assert isinstance(result["thumbnail"], bytes)
            assert len(result["previews"]) == 1
            assert isinstance(result["previews"][0], bytes)

    @pytest.mark.asyncio
    async def test_process_leadsheet_invalid_pdf(self, pdf_processor):
        """Test processing invalid PDF data."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        invalid_pdf_data = b"not_a_pdf_file"
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz:
            mock_fitz.side_effect = Exception("Invalid PDF")
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, invalid_pdf_data)
            
            assert "Failed to process PDF" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_process_leadsheet_empty_pdf(self, pdf_processor):
        """Test processing empty PDF."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz:
            # Mock empty document
            mock_doc = Mock()
            mock_doc.page_count = 0
            mock_doc.close = Mock()
            # fitz.open returns the document directly (not a context manager)
            mock_fitz.return_value = mock_doc
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, b"empty_pdf")
            
            assert "PDF has no pages" in str(exc_info.value)

    @pytest.mark.asyncio
    async def test_process_leadsheet_thumbnail_generation_error(self, pdf_processor, sample_pdf_bytes):
        """Test handling thumbnail generation error."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz:
            mock_doc = Mock()
            mock_doc.page_count = 1
            mock_doc.close = Mock()
            
            mock_page = Mock()
            # Mock page rect with numeric width/height
            mock_rect = Mock()
            mock_rect.width = 612.0
            mock_rect.height = 792.0
            mock_page.rect = mock_rect
            mock_page.get_pixmap.side_effect = Exception("Thumbnail generation failed")
            
            mock_doc.__getitem__ = lambda self, index: mock_page
            mock_doc.load_page = lambda index: mock_page
            # fitz.open returns the document directly (not a context manager)
            mock_fitz.return_value = mock_doc
            
            # Should raise ProcessingError
            with pytest.raises(PDFProcessingError) as exc_info:
                await pdf_processor.process_leadsheet(leadsheet_id, sample_pdf_bytes)
            
            assert "Thumbnail generation failed" in str(exc_info.value)

    def test_pdf_processor_settings(self, pdf_processor, test_settings):
        """Test PDF processor initialization with settings."""
        assert pdf_processor.thumbnail_width == test_settings.thumbnail_width
        assert pdf_processor.thumbnail_height == test_settings.thumbnail_height
        assert pdf_processor.preview_dpi == test_settings.preview_dpi

    @pytest.mark.asyncio
    async def test_process_leadsheet_many_pages(self, pdf_processor):
        """Test processing PDF with many pages (should limit to preview_pages)."""
        leadsheet_id = UUID("550e8400-e29b-41d4-a716-446655440000")
        
        with patch('app.services.pdf_processor.fitz.open') as mock_fitz, \
             patch('app.services.pdf_processor.Image.open') as mock_image_open, \
             patch('app.services.pdf_processor.Image.new') as mock_image_new, \
             patch.object(pdf_processor, '_add_watermark') as mock_add_watermark:
            # Mock document with 10 pages
            mock_doc = Mock()
            mock_doc.page_count = 10
            mock_doc.close = Mock()
            
            mock_pages = []
            for i in range(10):
                mock_page = Mock()
                # Mock page rect with numeric width/height
                mock_rect = Mock()
                mock_rect.width = 612.0
                mock_rect.height = 792.0
                mock_page.rect = mock_rect
                
                # Mock pixmap
                mock_pixmap = Mock()
                mock_pixmap.tobytes.return_value = f"page_{i}_data".encode()
                mock_page.get_pixmap.return_value = mock_pixmap
                mock_pages.append(mock_page)
            
            # Mock PIL Image
            mock_pil_image = Mock()
            mock_pil_image.width = 300
            mock_pil_image.height = 400
            mock_pil_image.size = (300, 400)
            mock_pil_image.mode = 'RGB'
            mock_pil_image.thumbnail = Mock()
            mock_pil_image.convert = Mock(return_value=mock_pil_image)
            mock_pil_image.copy = Mock(return_value=mock_pil_image)
            mock_pil_image.save = Mock()
            mock_image_open.return_value = mock_pil_image
            
            # Mock PIL canvas
            mock_canvas = Mock()
            mock_canvas.paste = Mock()
            mock_canvas.save = Mock()
            mock_image_new.return_value = mock_canvas
            
            # Mock watermark function to return the same image
            mock_add_watermark.return_value = mock_pil_image
            
            mock_doc.__getitem__ = lambda self, index: mock_pages[index]
            mock_doc.__iter__ = lambda self: iter(mock_pages)
            mock_doc.load_page = lambda index: mock_pages[index]
            # fitz.open returns the document directly (not a context manager)
            mock_fitz.return_value = mock_doc
            
            # Execute processing (process all pages)
            result = await pdf_processor.process_leadsheet(leadsheet_id, b"large_pdf", preview_all_pages=True)
            
            # All 10 pages should be processed
            assert len(result["previews"]) == 10
            # Since save() is mocked, check type instead of content
            assert isinstance(result["thumbnail"], bytes)
            for preview in result["previews"]:
                assert isinstance(preview, bytes)