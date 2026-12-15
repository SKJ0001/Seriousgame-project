"""D 단계 WebGL 후보를 로컬 브라우저에서 실행한다."""
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path


class WebBuildHandler(SimpleHTTPRequestHandler):
    def guess_type(self, path):
        if path.endswith(".br"):
            return super().guess_type(path[:-3])
        return super().guess_type(path)

    def end_headers(self):
        path = Path(self.translate_path(self.path))
        if path.suffix == ".br" and path.is_file():
            self.send_header("Content-Encoding", "br")
        super().end_headers()


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1] / "RainbowPlaytest/Builds/FirstPlay-V3-Web"
    if not (root / "index.html").is_file():
        raise SystemExit(f"WebGL 빌드를 먼저 생성해 주세요. {root}")
    with ThreadingHTTPServer(("127.0.0.1", 19876), partial(WebBuildHandler, directory=root)) as server:
        print("http://127.0.0.1:19876/", flush=True)
        server.serve_forever()
