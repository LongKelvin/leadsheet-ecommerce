"""
Generate a sample sheet music PDF for testing
Simulates a real leadsheet with musical notation layout
"""

import sys
from pathlib import Path


def generate_sample_leadsheet(output_path: str = "sample_leadsheet.pdf", num_pages: int = 3):
    """Generate a sample leadsheet PDF"""
    
    try:
        from reportlab.lib.pagesizes import letter
        from reportlab.lib.units import inch
        from reportlab.pdfgen import canvas
        from reportlab.lib import colors
        from reportlab.platypus import Table, TableStyle
    except ImportError:
        print("❌ Error: reportlab not installed")
        print("Install with: pip install reportlab")
        return False
    
    print(f"🎵 Generating sample leadsheet: {output_path}")
    print(f"📄 Pages: {num_pages}")
    print()
    
    # Create PDF
    c = canvas.Canvas(output_path, pagesize=letter)
    width, height = letter
    
    for page_num in range(1, num_pages + 1):
        print(f"   Creating page {page_num}/{num_pages}...")
        
        # Title
        c.setFont("Helvetica-Bold", 24)
        c.drawCentredString(width / 2, height - inch, f"Sample Lead Sheet - Page {page_num}")
        
        # Subtitle
        c.setFont("Helvetica", 12)
        c.drawCentredString(width / 2, height - inch - 0.3*inch, "Music by: Test Composer")
        
        # Key and tempo
        c.setFont("Helvetica-Bold", 10)
        c.drawString(inch, height - inch - 0.7*inch, "Key: C Major")
        c.drawString(width - 2*inch, height - inch - 0.7*inch, "Tempo: ♩ = 120")
        
        # Draw staff lines (simulate musical notation)
        y_start = height - 2*inch
        staff_height = 0.15*inch
        
        for staff in range(4):  # 4 staff systems
            y = y_start - (staff * 1.5*inch)
            
            # Draw 5 staff lines
            for line in range(5):
                line_y = y - (line * staff_height)
                c.setStrokeColor(colors.black)
                c.setLineWidth(1)
                c.line(inch, line_y, width - inch, line_y)
            
            # Draw bar lines
            for bar in range(5):
                bar_x = inch + (bar * ((width - 2*inch) / 4))
                c.line(bar_x, y, bar_x, y - 4*staff_height)
            
            # Add some "notes" (circles)
            c.setFillColor(colors.black)
            for note in range(12):
                note_x = inch + 0.2*inch + (note * 0.5*inch)
                note_y = y - (note % 5) * staff_height
                c.circle(note_x, note_y, 0.1*inch, fill=1)
            
            # Chord symbols
            c.setFont("Helvetica-Bold", 11)
            chords = ["C", "F", "G", "Am"]
            for i, chord in enumerate(chords):
                chord_x = inch + (i * ((width - 2*inch) / 4)) + 0.3*inch
                c.drawString(chord_x, y + 0.3*inch, chord)
        
        # Copyright notice
        c.setFont("Helvetica", 8)
        c.drawCentredString(
            width / 2, 
            0.5*inch, 
            f"© 2024 Sample Music Publishing • Page {page_num} of {num_pages}"
        )
        
        # Add page
        c.showPage()
    
    # Save PDF
    c.save()
    
    file_size = Path(output_path).stat().st_size / 1024
    print()
    print(f"✅ Sample leadsheet generated successfully!")
    print(f"📦 File: {output_path}")
    print(f"📊 Size: {file_size:.2f} KB")
    print(f"📄 Pages: {num_pages}")
    print()
    
    return True


def main():
    """Main entry point"""
    if len(sys.argv) > 1:
        output_path = sys.argv[1]
    else:
        output_path = "sample_leadsheet.pdf"
    
    if len(sys.argv) > 2:
        try:
            num_pages = int(sys.argv[2])
        except ValueError:
            print("Invalid page count. Using default (3 pages)")
            num_pages = 3
    else:
        num_pages = 3
    
    success = generate_sample_leadsheet(output_path, num_pages)
    sys.exit(0 if success else 1)


if __name__ == "__main__":
    main()