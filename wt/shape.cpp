// Prints the size of the pointer image that Windows really shows, read through desktop duplication.
#include <d3d11.h>
#include <dxgi1_2.h>
#include <stdio.h>
#include <vector>
#pragma comment(lib, "d3d11.lib")
#pragma comment(lib, "dxgi.lib")
#pragma comment(lib, "user32.lib")
// Grabs the desktop image. It contains the pointer when the pointer is too large for the display hardware.
static bool Grab(IDXGIOutputDuplication* dup, ID3D11Device* d, ID3D11DeviceContext* c, int x, int y, std::vector<DWORD>& px, UINT& w, UINT& h) {
    SetCursorPos(x, y);
    bool ok = false;
    for (int t = 0; t < 8; t++) {
        DXGI_OUTDUPL_FRAME_INFO fi; IDXGIResource* r;
        mouse_event(MOUSEEVENTF_MOVE, 0, 0, 0, 0);
        if (FAILED(dup->AcquireNextFrame(150, &fi, &r))) continue;
        ID3D11Texture2D *tex, *st; r->QueryInterface(&tex);
        D3D11_TEXTURE2D_DESC desc; tex->GetDesc(&desc);
        w = desc.Width; h = desc.Height;
        desc.Usage = D3D11_USAGE_STAGING; desc.BindFlags = 0; desc.CPUAccessFlags = D3D11_CPU_ACCESS_READ; desc.MiscFlags = 0;
        d->CreateTexture2D(&desc, 0, &st); c->CopyResource(st, tex);
        D3D11_MAPPED_SUBRESOURCE m; c->Map(st, 0, D3D11_MAP_READ, 0, &m);
        px.resize(w * h);
        for (UINT i = 0; i < h; i++) memcpy(&px[i * w], (BYTE*)m.pData + i * m.RowPitch, w * 4);
        c->Unmap(st, 0); st->Release(); tex->Release(); r->Release(); dup->ReleaseFrame(); ok = true;
    }
    return ok;
}

int main(int argc, char** argv) {
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    IDXGIFactory1* f; CreateDXGIFactory1(__uuidof(IDXGIFactory1), (void**)&f);
    IDXGIAdapter1* a; HRESULT hr = E_FAIL;
    for (UINT i = 0; f->EnumAdapters1(i, &a) == S_OK; i++) {
        IDXGIOutput* o;
        for (UINT j = 0; a->EnumOutputs(j, &o) == S_OK; j++) {
            ID3D11Device* d; ID3D11DeviceContext* c; IDXGIOutput1* o1; IDXGIOutputDuplication* dup;
            hr = D3D11CreateDevice(a, D3D_DRIVER_TYPE_UNKNOWN, 0, D3D11_CREATE_DEVICE_BGRA_SUPPORT, 0, 0, D3D11_SDK_VERSION, &d, 0, &c);
            if (FAILED(hr)) continue;
            o->QueryInterface(&o1);
            if (FAILED(hr = o1->DuplicateOutput(d, &dup))) continue;
            if (argc > 2) {
                std::vector<DWORD> p, q; UINT w = 0, h = 0;
                if (!Grab(dup, d, c, 300, 250, p, w, h) || !Grab(dup, d, c, 800, 600, q, w, h)) { printf("no frame"); return 1; }
                int x0 = 9999, y0 = 9999, x1 = -1, y1 = -1;
                for (int y = 240; y < 520; y++) for (int x = 290; x < 600; x++) if ((p[y * w + x] ^ q[y * w + x]) & 0xffffff) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                FILE* o = fopen(argv[1], "wb"); fprintf(o, "%u %u %u 0\n", w, h, w * 4); fwrite(p.data(), 4, p.size(), o); fclose(o);
                std::vector<char> name(argv[1], argv[1] + strlen(argv[1])); name.push_back('q'); name.push_back(0);
                o = fopen(name.data(), "wb"); fprintf(o, "%u %u %u 0\n", w, h, w * 4); fwrite(q.data(), 4, q.size(), o); fclose(o);
                printf("%dx%d", x1 - x0 + 1, y1 - y0 + 1); return 0;
            }
            for (int t = 0; t < 40; t++) {
                mouse_event(MOUSEEVENTF_MOVE, t % 2 ? 3 : -3, 0, 0, 0);
                DXGI_OUTDUPL_FRAME_INFO fi; IDXGIResource* r;
                hr = dup->AcquireNextFrame(100, &fi, &r);
                if (FAILED(hr)) continue;
                if (fi.PointerShapeBufferSize) {
                    std::vector<BYTE> b(fi.PointerShapeBufferSize); UINT n; DXGI_OUTDUPL_POINTER_SHAPE_INFO s;
                    dup->GetFramePointerShape((UINT)b.size(), b.data(), &n, &s);
                    if (argc > 1) { FILE* o = fopen(argv[1], "wb"); if (o) { fprintf(o, "%u %u %u %u\n", s.Width, s.Height, s.Pitch, s.Type); fwrite(b.data(), 1, n, o); fclose(o); } }
                    printf("%u", s.Width); return 0;
                }
                r->Release(); dup->ReleaseFrame();
            }
        }
    }
    printf("none(0x%08lx)", (unsigned long)hr); return 1;
}
