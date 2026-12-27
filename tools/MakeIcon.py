from PIL import Image, ImageDraw
N=1024
im=Image.new('RGBA',(N,N))
d=ImageDraw.Draw(im)
d.rounded_rectangle((28,28,996,996),radius=239,fill="#131320",outline="#353547",width=14)
def part(coords,fill):
 d.polygon([(x*22.4+110,y*22.4+138) for x,y in coords],fill=fill)
part([(3,28),(3,9),(26,1),(26,9),(11,14),(11,25)],"#C9C0FF")
part([(12,31),(12,16),(33,9),(33,17),(20,21),(20,28)],"#A695FF")
part([(21,23),(28,21),(28,31),(21,34)],"#8066F0")
im=im.resize((256,256),Image.Resampling.LANCZOS)
im.save("Folio.ico",sizes=[(v,v) for v in [16,20,24,32,40,48,64,96,128,256]])
im.save("Mark.png")
