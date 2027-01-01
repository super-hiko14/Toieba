import http.server,socketserver,os
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)),'page'))
class H(http.server.SimpleHTTPRequestHandler):
    def log_message(s,*a): pass
class S(socketserver.ThreadingTCPServer): allow_reuse_address=True
S(('127.0.0.1',8099),H).serve_forever()
