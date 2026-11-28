"""Synthetic regression test for the runtime's common alpha-blend fast path.
Run: python test-blend-equivalence.py /path/to/patched/psp-recomp
Requires Git and a GCC-compatible C compiler (CC or gcc).
No game inputs are used.
"""
from pathlib import Path
import os, re, subprocess, sys, tempfile
if len(sys.argv) != 2:
    raise SystemExit(__doc__)
runtime = Path(sys.argv[1]).resolve()
base = "5aea9d3c8fdbb37697748113d0616850dd2cb5db"
old = subprocess.check_output(["git", "show", base+":src/rt/ge.c"],cwd=runtime).decode()
new = (runtime/"src/rt/ge.c").read_text(encoding="utf-8")
assert "Common additive source-alpha blend" in new, "Apply the patch first."
names = r"\b(color_component|blend_factor|blend_term|ge_blend_rgb)\b"
def extract(s, prefix):
    s = s[s.index("static int color_component("):s.index("uint32_t ge_logic_apply(")]
    return re.sub(names, lambda m: prefix + m.group(1), s)
h = """#include <stdint.h>
#include <stdlib.h>
#include <stdio.h>
typedef struct GeRgb { int32_t r,g,b; } GeRgb;
"""
main = r"""
int main(void) {
    for (uint32_t a=0; a<256; a++)
        for (uint32_t s=0; s<256; s++)
            for (uint32_t d=0; d<256; d++) {
                uint32_t src=(a<<24)|(s<<16)|(s<<8)|s;
                uint32_t dst=0xff000000u|(d<<16)|(d<<8)|d;
                GeRgb x=old_ge_blend_rgb(0x32,0,0,src,dst);
                GeRgb y=new_ge_blend_rgb(0x32,0,0,src,dst);
                if(x.r!=y.r || x.g!=y.g || x.b!=y.b) return 1;
            }
    puts("PASS: 16,777,216 synthetic source-alpha cases");
    return 0;
}
"""
with tempfile.TemporaryDirectory() as tmp:
    p=Path(tmp)
    src=p/"test.c"
    exe=p/("test.exe" if os.name=="nt" else "test")
    src.write_text(h+extract(old,"old_")+extract(new,"new_")+main,encoding="utf-8")
    subprocess.run([os.environ.get("CC","gcc"),"-std=c11","-O2",str(src),"-o",str(exe)],check=True)
    subprocess.run([str(exe)],check=True)
