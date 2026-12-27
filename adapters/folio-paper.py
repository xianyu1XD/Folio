import sys, json, re, zipfile, subprocess, math
from pathlib import Path
from lxml import etree as et
from PIL import Image, ImageStat, ImageFont, ImageDraw
import secrets, os
spec=json.loads(Path("source.json").read_text(encoding="utf-8-sig"))
mode, ext=sys.argv[1:3]
book=Path("out/book."+ext)
parts=[[spec["title"],spec["lead"]]]+[[row[k] for k in ("heading","body","action")] for row in spec["sections"]]
def check(ok,why):
    if not ok: raise ValueError(why)
def make_document():
    from docx import Document
    from docx.shared import Pt,Cm,RGBColor
    from docx.oxml.ns import qn
    from docx.enum.style import WD_STYLE_TYPE
    book.parent.mkdir()
    doc=Document()
    area=doc.sections[0]
    area.page_width=Cm(21)
    area.page_height=Cm(29.7)
    area.left_margin=area.right_margin=Cm(2.45)
    area.top_margin=area.bottom_margin=Cm(2.25)
    def style(name,size,bold,tone,before,after,spacing,link):
        s=doc.styles[name] if name in doc.styles else doc.styles.add_style(name,WD_STYLE_TYPE.PARAGRAPH)
        s.font.name="Microsoft YaHei"
        s.element.rPr.rFonts.set(qn("w:eastAsia"),"Microsoft YaHei")
        s.font.size=Pt(size)
        s.font.bold=bold
        s.font.color.rgb=RGBColor.from_string(tone)
        p=s.paragraph_format
        p.line_spacing=Pt(spacing)
        p.space_before=Pt(before)
        p.space_after=Pt(after)
        p.keep_with_next=link
        p.widow_control=True
    style("Normal",11.5,False,"233E4A",0,6,20,True)
    style("Brief title",24,True,"102E39",0,10,36,True)
    style("Summary",13,False,"006B62",0,10,22,True)
    style("Heading 1",15,True,"102E39",10,5,24,True)
    style("Recommendation",11.5,False,"006B62",0,6,20,False)
    doc.core_properties.title=spec["title"]
    doc.core_properties.author="Folio"
    for group,roles in [(parts[0],["Brief title","Summary"])]+[(r,["Heading 1","Normal","Recommendation"]) for r in parts[1:]]:
        for text,role in zip(group,roles):
            doc.add_paragraph(text,role)
    doc.save(book)

def verify_package():
    with zipfile.ZipFile(book) as z:
        check(z.testzip() is None,"文件损坏")
        for name in z.namelist():
            check(not re.search(r'vbaProject|embeddings/|activex/',name,re.I),"存在活动内容")
            if name.endswith(".rels"):
                check(all(n.get("TargetMode")!="External" for n in et.fromstring(z.read(name))),"存在外部引用")
        if ext=="docx":
            got=et.fromstring(z.read("word/document.xml")).xpath('//*[local-name()="t"]/text()')
            check(got==sum(parts,[]),"Word 文字丢失或顺序改变")
        else:
            check(len([n for n in z.namelist() if re.fullmatch(r"ppt/slides/slide\d+\.xml",n)])==len(parts),"PPT 页数错误")
            for n,expected in enumerate(parts,1):
                got=et.fromstring(z.read("ppt/slides/slide%d.xml"%n)).xpath('//*[local-name()="t"]/text()')
                check(sorted(got)==sorted(expected),"第%d页文字与原稿不符"%n)

def images():
    count=len(parts)
    if ext=="docx":
        from pypdf import PdfReader
        pdf=PdfReader("book.pdf")
        count=len(pdf.pages)
        check(1<=count<=3,"Word 超过三页，请使用完整工作流")
        norm=lambda s:re.sub(r"\s+","",s)
        actual=[norm(page.extract_text()) for page in pdf.pages]
        check(all(len(p)>=42 for p in actual),"Word 出现空白页或孤行")
        check("".join(actual)==norm("".join(sum(parts,[]))),"Word 实际渲染文字不完整")
        subprocess.run([sys.argv[3],"-png","-scale-to","1440","book.pdf","page"],check=True,timeout=25)
    cols=1 if count==1 else (min(3,count) if ext=="docx" else 2)
    w,h=(840,1188) if ext=="docx" else (960,540)
    if count<=2 and ext=="pptx": w,h=1280,720
    sheet=Image.new("RGB",(cols*(w+8),68+math.ceil(count/cols)*(h+8)),"#bec8cb")
    for i in range(count):
        with Image.open("page-%d.png"%(i+1)) as im:
            check(abs(im.width/im.height-w/h)<.008 and ImageStat.Stat(im.convert("L")).stddev[0]>5,"第%d页比例错误或近乎空白"%(i+1))
            sheet.paste(im.convert("RGB").resize((w,h),Image.Resampling.LANCZOS),(4+i%cols*(w+8),72+i//cols*(h+8)))
    pin=str(100000+secrets.randbelow(900000))
    Path("pin.txt").write_text(pin)
    font=ImageFont.truetype(str(Path(os.environ["SystemRoot"])/"Fonts"/"arialbd.ttf"),44)
    ImageDraw.Draw(sheet).text((18,5),"ID "+pin,font=font,fill="#0B2836")
    for quality in (92,86,80):
        sheet.save("proof.jpg",quality=quality,optimize=True)
        if Path("proof.jpg").stat().st_size<890000:break
    Path("pages.txt").write_text(str(count))
if mode=="prepare":
    if ext=="docx": make_document()
    verify_package()
elif mode=="review":images()
else:raise ValueError("unknown mode")
