"""
PDF processing service for converting leadsheet PDFs to thumbnails and previews.

Uses PyMuPDF (fitz) for fast PDF rendering and Pillow for image optimization.
"""

import fitz  # PyMuPDF
from PIL import Image
import io
import logging
from pathlib import Path
from typing import Tuple, List, Dict
from uuid import uuid4

from app.config import settings


logger = logging.getLogger(__name__)


class PDFProcessingError(Exception):
    """Raised when PDF processing fails."""
    pass


class PDFProcessor:
    """Service for processing PDF files into thumbnails and preview images."""
    
    def __init__(self):
        self.thumbnail_width = settings.thumbnail_width
        self.thumbnail_height = settings.thumbnail_height
        self.preview_dpi = settings.preview_dpi
        self.max_preview_pages = settings.max_preview_pages
    
    async def generate_thumbnail(self, pdf_bytes: bytes) -> Tuple[bytes, str]:
        """
        Generate a thumbnail from the first page of a PDF.
        
        Args:
            pdf_bytes: PDF file content as bytes
            
        Returns:
            Tuple of (thumbnail_bytes, content_type)
            
        Raises:
            PDFProcessingError: If thumbnail generation fails
        """
        try:
            logger.info("Starting thumbnail generation")
            
            # Open PDF from bytes
            pdf_document = fitz.open(stream=pdf_bytes, filetype="pdf")
            
            if pdf_document.page_count == 0:
                raise PDFProcessingError("PDF has no pages")
            
            # Get first page
            page = pdf_document.load_page(0)
            
            # Calculate scaling factor to fit target dimensions
            page_rect = page.rect
            scale_x = self.thumbnail_width / page_rect.width
            scale_y = self.thumbnail_height / page_rect.height
            scale = min(scale_x, scale_y)  # Maintain aspect ratio
            
            # Render page to pixmap with scaling
            matrix = fitz.Matrix(scale, scale)
            pixmap = page.get_pixmap(matrix=matrix, alpha=False)
            
            # Convert to PIL Image for optimization
            img_bytes = pixmap.tobytes("png")
            img = Image.open(io.BytesIO(img_bytes))
            
            # Ensure RGB mode (remove alpha channel if present)
            if img.mode != 'RGB':
                img = img.convert('RGB')
            
            # Optimize and compress
            output = io.BytesIO()
            img.save(output, format='JPEG', quality=85, optimize=True)
            thumbnail_bytes = output.getvalue()
            
            pdf_document.close()
            
            logger.info(
                f"Thumbnail generated successfully: {len(thumbnail_bytes)} bytes, "
                f"dimensions {img.width}x{img.height}"
            )
            
            return thumbnail_bytes, "image/jpeg"
            
        except fitz.fitz.FileDataError as e:
            logger.error(f"Invalid PDF file: {e}")
            raise PDFProcessingError(f"Invalid PDF file: {e}")
        except Exception as e:
            logger.error(f"Thumbnail generation failed: {e}", exc_info=True)
            raise PDFProcessingError(f"Thumbnail generation failed: {e}")
    
    async def generate_preview_pages(self, pdf_bytes: bytes) -> Tuple[List[bytes], Dict[str, int]]:
        """
        Generate preview page images from PDF.
        
        Args:
            pdf_bytes: PDF file content as bytes
            
        Returns:
            Tuple of (list of page image bytes, metadata dict)
            
        Raises:
            PDFProcessingError: If preview generation fails
        """
        try:
            logger.info("Starting preview page generation")
            
            # Open PDF from bytes
            pdf_document = fitz.open(stream=pdf_bytes, filetype="pdf")
            page_count = pdf_document.page_count
            
            if page_count == 0:
                raise PDFProcessingError("PDF has no pages")
            
            # Determine how many pages to process
            pages_to_process = min(page_count, self.max_preview_pages)
            preview_images = []
            
            # Calculate DPI scaling factor
            # Standard PDF is 72 DPI, we want higher resolution for previews
            scale_factor = self.preview_dpi / 72.0
            matrix = fitz.Matrix(scale_factor, scale_factor)
            
            for page_num in range(pages_to_process):
                logger.debug(f"Processing preview page {page_num + 1}/{pages_to_process}")
                
                page = pdf_document.load_page(page_num)
                pixmap = page.get_pixmap(matrix=matrix, alpha=False)
                
                # Convert to PNG bytes
                img_bytes = pixmap.tobytes("png")
                
                # Optimize with PIL
                img = Image.open(io.BytesIO(img_bytes))
                if img.mode != 'RGB':
                    img = img.convert('RGB')
                
                output = io.BytesIO()
                img.save(output, format='PNG', optimize=True)
                preview_images.append(output.getvalue())
            
            pdf_document.close()
            
            metadata = {
                "total_pages": page_count,
                "processed_pages": pages_to_process,
                "dpi": self.preview_dpi
            }
            
            logger.info(
                f"Preview generation completed: {pages_to_process} pages processed "
                f"from {page_count} total pages"
            )
            
            return preview_images, metadata
            
        except fitz.fitz.FileDataError as e:
            logger.error(f"Invalid PDF file: {e}")
            raise PDFProcessingError(f"Invalid PDF file: {e}")
        except Exception as e:
            logger.error(f"Preview generation failed: {e}", exc_info=True)
            raise PDFProcessingError(f"Preview generation failed: {e}")
    
    async def get_page_count(self, pdf_bytes: bytes) -> int:
        """
        Get the number of pages in a PDF.
        
        Args:
            pdf_bytes: PDF file content as bytes
            
        Returns:
            Number of pages
            
        Raises:
            PDFProcessingError: If PDF cannot be read
        """
        try:
            pdf_document = fitz.open(stream=pdf_bytes, filetype="pdf")
            page_count = pdf_document.page_count
            pdf_document.close()
            return page_count
        except Exception as e:
            logger.error(f"Failed to read PDF page count: {e}")
            raise PDFProcessingError(f"Failed to read PDF page count: {e}")
    
    async def process_leadsheet(self, leadsheet_id, pdf_bytes: bytes) -> Dict:
        """
        Process a leadsheet PDF to generate thumbnail and preview images.
        
        Args:
            leadsheet_id: UUID of the leadsheet
            pdf_bytes: PDF file content as bytes
            
        Returns:
            Dictionary containing thumbnail and previews data
            
        Raises:
            PDFProcessingError: If processing fails
        """
        try:
            logger.info(f"Processing leadsheet {leadsheet_id}")
            
            # Generate thumbnail
            thumbnail_bytes, _ = await self.generate_thumbnail(pdf_bytes)
            
            # Generate preview pages
            preview_pages, metadata = await self.generate_preview_pages(pdf_bytes)
            
            result = {
                "thumbnail": thumbnail_bytes,
                "previews": preview_pages
            }
            
            logger.info(f"Leadsheet {leadsheet_id} processed successfully - thumbnail + {len(preview_pages)} previews")
            return result
            
        except Exception as e:
            logger.error(f"Failed to process leadsheet {leadsheet_id}: {e}")
            raise PDFProcessingError(f"Failed to process PDF: {e}")
