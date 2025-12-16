"""
PDF processing service for converting leadsheet PDFs to thumbnails and previews.

Uses PyMuPDF (fitz) for fast PDF rendering and Pillow for image optimization.
"""

import fitz  # PyMuPDF
from PIL import Image, ImageDraw, ImageFont
import io
import logging
import math
from typing import List, Tuple, Dict

from app.core.config import settings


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
    
    def _add_watermark(self, img: Image.Image) -> Image.Image:
        """
        Add a large diagonal watermark to an image.
        
        Args:
            img: PIL Image to watermark
            
        Returns:
            Watermarked PIL Image
        """
        # Create a copy to avoid modifying original
        watermarked = img.copy()
        width, height = watermarked.size
        
        # Create transparent overlay
        overlay = Image.new('RGBA', watermarked.size, (0, 0, 0, 0))
        draw = ImageDraw.Draw(overlay)
        
        # Calculate diagonal angle from bottom-left to top-right
        diagonal_angle = math.degrees(math.atan2(height, width))
        
        # Calculate font size based on image dimensions (approximately 8% of diagonal)
        diagonal_length = math.sqrt(width**2 + height**2)
        font_size = int(diagonal_length * 0.08)
        
        # Try to load a bold font, fallback to default
        try:
            # Try common font paths (adjust based on your system)
            font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", font_size)
        except:
            try:
                font = ImageFont.truetype("arial.ttf", font_size)
            except:
                # Fallback to default font with size
                font = ImageFont.load_default()
                logger.warning("Could not load TrueType font, using default font")
        
        # Watermark text
        watermark_text = "Lead Sheet Preview"
        
        # Get text bounding box to calculate size
        bbox = draw.textbbox((0, 0), watermark_text, font=font)
        text_width = bbox[2] - bbox[0]
        text_height = bbox[3] - bbox[1]
        
        # Create a separate image for the rotated text
        text_image = Image.new('RGBA', (text_width + 40, text_height + 40), (0, 0, 0, 0))
        text_draw = ImageDraw.Draw(text_image)
        
        # Draw text with semi-transparent dark color for visibility
        text_draw.text(
            (20, 20),
            watermark_text,
            fill=(80, 80, 80, 180),  # Dark gray with 70% opacity
            font=font
        )
        
        # Rotate text to diagonal angle
        rotated_text = text_image.rotate(
            diagonal_angle,
            expand=True,
            fillcolor=(0, 0, 0, 0)
        )
        
        # Calculate position to center the watermark
        text_x = (width - rotated_text.width) // 2
        text_y = (height - rotated_text.height) // 2
        
        # Paste rotated text onto overlay
        overlay.paste(rotated_text, (text_x, text_y), rotated_text)
        
        # Composite the overlay onto the original image
        if watermarked.mode != 'RGBA':
            watermarked = watermarked.convert('RGBA')
        
        watermarked = Image.alpha_composite(watermarked, overlay)
        
        # Convert back to RGB for JPEG/PNG saving
        if watermarked.mode == 'RGBA':
            rgb_img = Image.new('RGB', watermarked.size, (255, 255, 255))
            rgb_img.paste(watermarked, mask=watermarked.split()[3])
            return rgb_img
        
        return watermarked
    
    async def generate_thumbnail(self, pdf_bytes: bytes) -> Tuple[bytes, str]:
        """
        Generate an optimized thumbnail from the first page of a PDF.
        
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
            page_rect = page.rect
            
            # Calculate scaling to fit thumbnail dimensions while maintaining aspect ratio
            # Use higher DPI for better quality thumbnail
            target_width = self.thumbnail_width
            target_height = self.thumbnail_height
            
            # Calculate scale to fit within bounds
            scale_x = target_width / page_rect.width
            scale_y = target_height / page_rect.height
            scale = min(scale_x, scale_y) * 2.0  # 2x for better quality
            
            # Render page at higher resolution
            matrix = fitz.Matrix(scale, scale)
            pixmap = page.get_pixmap(matrix=matrix, alpha=False)
            
            # Convert to PIL Image
            img_bytes = pixmap.tobytes("png")
            img = Image.open(io.BytesIO(img_bytes))
            
            # Resize to exact thumbnail dimensions using high-quality resampling
            img.thumbnail((target_width, target_height), Image.Resampling.LANCZOS)
            
            # Create a white canvas for the thumbnail
            canvas = Image.new('RGB', (target_width, target_height), (255, 255, 255))
            
            # Center the image on the canvas
            offset_x = (target_width - img.width) // 2
            offset_y = (target_height - img.height) // 2
            canvas.paste(img, (offset_x, offset_y))
            
            # Optimize and compress
            output = io.BytesIO()
            canvas.save(output, format='JPEG', quality=90, optimize=True)
            thumbnail_bytes = output.getvalue()
            
            pdf_document.close()
            
            logger.info(
                f"Thumbnail generated: {len(thumbnail_bytes)} bytes, "
                f"dimensions {target_width}x{target_height}"
            )
            
            return thumbnail_bytes, "image/jpeg"
            
        except fitz.fitz.FileDataError as e:
            logger.error(f"Invalid PDF file: {e}")
            raise PDFProcessingError(f"Invalid PDF file: {e}")
        except Exception as e:
            logger.error(f"Thumbnail generation failed: {e}", exc_info=True)
            raise PDFProcessingError(f"Thumbnail generation failed: {e}")
    
    async def generate_preview(
        self, 
        pdf_bytes: bytes, 
        all_pages: bool = False,
        max_pages: int = None
    ) -> Tuple[List[bytes], Dict[str, int]]:
        """
        Generate watermarked preview image(s) from PDF.
        
        Args:
            pdf_bytes: PDF file content as bytes
            all_pages: If True, render all pages. If False, render only first page
            max_pages: Maximum number of pages to render (only used if all_pages=True)
            
        Returns:
            Tuple of (list of preview_image_bytes, metadata dict)
            Note: Returns list even for single page for consistent interface
            
        Raises:
            PDFProcessingError: If preview generation fails
        """
        try:
            logger.info(f"Starting preview generation (all_pages={all_pages})")
            
            # Open PDF from bytes
            pdf_document = fitz.open(stream=pdf_bytes, filetype="pdf")
            page_count = pdf_document.page_count
            
            if page_count == 0:
                raise PDFProcessingError("PDF has no pages")
            
            # Determine how many pages to process
            if all_pages:
                pages_to_process = min(page_count, max_pages) if max_pages else page_count
            else:
                pages_to_process = 1  # Only first page
            
            preview_images = []
            
            # Calculate DPI scaling factor (higher DPI for better watermark visibility)
            scale_factor = self.preview_dpi / 72.0
            matrix = fitz.Matrix(scale_factor, scale_factor)
            
            for page_num in range(pages_to_process):
                logger.debug(f"Processing preview page {page_num + 1}/{pages_to_process}")
                
                page = pdf_document.load_page(page_num)
                pixmap = page.get_pixmap(matrix=matrix, alpha=False)
                
                # Convert to PIL Image
                img_bytes = pixmap.tobytes("png")
                img = Image.open(io.BytesIO(img_bytes))
                
                # Ensure RGB mode
                if img.mode != 'RGB':
                    img = img.convert('RGB')
                
                # Add watermark
                watermarked_img = self._add_watermark(img)
                
                # Save as PNG with optimization
                output = io.BytesIO()
                watermarked_img.save(output, format='PNG', optimize=True, compress_level=6)
                preview_images.append(output.getvalue())
            
            pdf_document.close()
            
            metadata = {
                "total_pages": page_count,
                "processed_pages": pages_to_process,
                "dpi": self.preview_dpi
            }
            
            logger.info(
                f"Preview generated: {pages_to_process} page(s) "
                f"with watermarks from {page_count} total pages"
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
    
    async def process_leadsheet(
        self, 
        leadsheet_id, 
        pdf_bytes: bytes,
        preview_all_pages: bool = False
    ) -> Dict:
        """
        Process a leadsheet PDF to generate thumbnail and watermarked preview image(s).
        
        Args:
            leadsheet_id: UUID of the leadsheet
            pdf_bytes: PDF file content as bytes
            preview_all_pages: If True, generate previews for all pages. 
                             If False (default), generate preview for first page only
            
        Returns:
            Dictionary containing thumbnail and preview data
            
        Raises:
            PDFProcessingError: If processing fails
        """
        try:
            logger.info(
                f"Processing leadsheet {leadsheet_id} "
                f"(preview_all_pages={preview_all_pages})"
            )
            
            # Generate thumbnail
            thumbnail_bytes, _ = await self.generate_thumbnail(pdf_bytes)
            
            # Generate watermarked preview(s)
            preview_images, metadata = await self.generate_preview(
                pdf_bytes, 
                all_pages=preview_all_pages
            )
            
            result = {
                "thumbnail": thumbnail_bytes,
                "previews": preview_images,  # List of preview images
                "metadata": metadata
            }
            
            logger.info(
                f"Leadsheet {leadsheet_id} processed successfully - "
                f"thumbnail + {len(preview_images)} watermarked preview(s) "
                f"(total pages: {metadata['total_pages']})"
            )
            return result
            
        except Exception as e:
            logger.error(f"Failed to process leadsheet {leadsheet_id}: {e}")
            raise PDFProcessingError(f"Failed to process PDF: {e}")