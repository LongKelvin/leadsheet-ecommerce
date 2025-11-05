"""
Local test script for PDF processor
Tests thumbnail and preview generation with watermarks
"""

import asyncio
import sys
from pathlib import Path
from datetime import datetime
import argparse

# Add parent directory to Python path so we can import from 'app'
current_dir = Path(__file__).parent
parent_dir = current_dir.parent
if str(parent_dir) not in sys.path:
    sys.path.insert(0, str(parent_dir))


def create_mock_settings():
    """Create mock settings for testing"""
    class MockSettings:
        thumbnail_width = 400
        thumbnail_height = 600
        preview_dpi = 150
    
    return MockSettings()


async def test_pdf_processing(pdf_path: str, all_pages: bool = False):
    """Test PDF processing locally"""
    
    print("\n" + "="*70)
    print("  PDF Processor Test - Watermark & Thumbnail Generation")
    print("="*70 + "\n")
    
    # Mock settings before import
    import sys
    from unittest.mock import MagicMock, Mock
    
    # Create mock settings
    mock_settings = create_mock_settings()
    
    # Create minimal mock modules
    mock_config = Mock()
    mock_config.settings = mock_settings
    
    sys.modules['app.config'] = mock_config
    
    # Now import the processor
    from app.services.pdf_processor import PDFProcessor
    
    # PDFProcessingError might not exist, so we'll catch generic Exception
    PDFProcessingError = Exception
    
    pdf_file = Path(pdf_path)
    
    if not pdf_file.exists():
        print(f"❌ Error: PDF file not found: {pdf_path}")
        return False
    
    print(f"📄 Input File: {pdf_file.name}")
    print(f"📦 File Size: {pdf_file.stat().st_size / 1024:.2f} KB")
    print(f"🎨 Preview Mode: {'All pages' if all_pages else 'First page only'}")
    print(f"🔒 Watermark: Enabled ('Lead Sheet Preview')")
    print()
    
    # Read PDF bytes
    with open(pdf_file, 'rb') as f:
        pdf_bytes = f.read()
    
    # Create processor
    processor = PDFProcessor()
    
    try:
        print("⏳ Processing...")
        print()
        
        # Get page count
        page_count = await processor.get_page_count(pdf_bytes)
        print(f"📊 Total Pages: {page_count}")
        print()
        
        # Process leadsheet
        start_time = datetime.now()
        result = await processor.process_leadsheet(
            leadsheet_id="test-123",
            pdf_bytes=pdf_bytes,
            preview_all_pages=all_pages
        )
        elapsed = (datetime.now() - start_time).total_seconds()
        
        print("✅ Processing Complete!")
        print(f"⏱️  Processing Time: {elapsed:.2f} seconds")
        print()
        
        # Save outputs
        output_dir = Path("output")
        output_dir.mkdir(exist_ok=True)
        
        timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
        base_name = f"{pdf_file.stem}_{timestamp}"
        
        # Save thumbnail
        thumbnail_path = output_dir / f"{base_name}_thumbnail.jpg"
        with open(thumbnail_path, 'wb') as f:
            f.write(result['thumbnail'])
        
        print(f"📸 Thumbnail saved:")
        print(f"   {thumbnail_path}")
        print(f"   Size: {len(result['thumbnail']) / 1024:.2f} KB")
        print(f"   Dimensions: {mock_settings.thumbnail_width}x{mock_settings.thumbnail_height}px")
        print()
        
        # Save previews
        preview_count = len(result['previews'])
        print(f"🔒 Watermarked Preview{'s' if preview_count > 1 else ''} saved: {preview_count} page(s)")
        
        for idx, preview_bytes in enumerate(result['previews'], 1):
            preview_path = output_dir / f"{base_name}_preview_page{idx}.png"
            with open(preview_path, 'wb') as f:
                f.write(preview_bytes)
            
            print(f"   Page {idx}: {preview_path.name}")
            print(f"   Size: {len(preview_bytes) / 1024:.2f} KB")
        
        print()
        
        # Metadata
        metadata = result['metadata']
        print("📋 Metadata:")
        print(f"   Total Pages: {metadata['total_pages']}")
        print(f"   Processed Pages: {metadata['processed_pages']}")
        print(f"   DPI: {metadata['dpi']}")
        print()
        
        print("="*70)
        print("✅ SUCCESS - All files generated successfully!")
        print("="*70)
        print()
        print("📂 Output Location:")
        print(f"   {output_dir.absolute()}")
        print()
        
        if preview_count == 1:
            print("💡 Tip: Preview shows first page only (default)")
            print("   Run with --all-pages to generate all pages")
        else:
            print(f"💡 Tip: Generated {preview_count} pages with watermarks")
        
        print()
        print("🔍 Quality Check:")
        print("   • Thumbnail should be centered and clear")
        print("   • Watermark should be visible diagonally")
        print("   • Text should read 'Lead Sheet Preview'")
        print("   • Sheet music should still be readable")
        print()
        
        return True
        
    except PDFProcessingError as e:
        print(f"\n❌ Processing Error: {e}")
        return False
    except Exception as e:
        print(f"\n❌ Unexpected Error: {e}")
        import traceback
        traceback.print_exc()
        return False


def main():
    """Main entry point"""
    parser = argparse.ArgumentParser(
        description='Test PDF processor with watermark generation'
    )
    parser.add_argument(
        'pdf_path',
        help='Path to PDF file to process'
    )
    parser.add_argument(
        '--all-pages',
        action='store_true',
        help='Generate previews for all pages (default: first page only)'
    )
    
    args = parser.parse_args()
    
    # Run async test
    success = asyncio.run(test_pdf_processing(args.pdf_path, args.all_pages))
    
    sys.exit(0 if success else 1)


if __name__ == "__main__":
    main()