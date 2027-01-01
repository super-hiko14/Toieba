# 本物の 1.4.0 に、作った version.json と exe を見せるための、仮の super-hiko14.com (試験用の Windows の中だけ)
import http.server,socketserver,ssl,os,sys
os.chdir(sys.argv[1])
class H(http.server.SimpleHTTPRequestHandler):
    def log_message(s,f,*a): print(f%a,flush=True)
class S(socketserver.ThreadingTCPServer): allow_reuse_address=True; daemon_threads=True
c=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); c.load_cert_chain('../crt.pem','../key.pem')
s=S(('127.0.0.1',443),H); s.socket=c.wrap_socket(s.socket,server_side=True,do_handshake_on_connect=False); s.serve_forever()
