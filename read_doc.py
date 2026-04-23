import sys
import io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')

from docx import Document
doc = Document(r'C:\Users\mateo\Downloads\DEitas_Diseño_del_Juego.docx')
for p in doc.paragraphs:
    if p.text.strip():
        style = p.style.name if p.style else 'None'
        print(style + ' | ' + p.text[:200])
