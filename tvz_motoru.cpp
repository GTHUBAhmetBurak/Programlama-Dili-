#include <iostream>
#include <string>
#include <vector>
#include <unordered_map>
#include <memory>
#include <cctype>
#include <stdexcept>
#include <fstream>
#include <sstream>

using namespace std;

/* =========================================================
   1. HATA YÖNETÝMÝ VE YARDIMCI METOTLAR
========================================================= */
struct TVZError : public std::exception {
    string msg;
    TVZError(int line, int col, const string& m) {
        msg = "TVZ Hatasi -> Satir " + to_string(line) + ": " + m;
    }
    const char* what() const noexcept override { return msg.c_str(); }
};

static string readAllText(const string& path) {
    ifstream f(path, ios::binary);
    if (!f) throw runtime_error("Dosya acilamadi: " + path);
    ostringstream ss; ss << f.rdbuf(); string s = ss.str();
    // Görünmez UTF-8 BOM karakterini temizle
    if (s.size() >= 3 && (unsigned char)s[0] == 0xEF && (unsigned char)s[1] == 0xBB && (unsigned char)s[2] == 0xBF) s = s.substr(3);
    return s;
}

/* =========================================================
   2. VERÝ TÝPLERÝ (Value)
========================================================= */
struct Value {
    enum class Type { NONE, INT, STRING, BOOL };
    Type type = Type::NONE;
    int i = 0;
    string s;

    static Value Int(int v) { Value x; x.type = Type::INT; x.i = v; return x; }
    static Value Str(string v) { Value x; x.type = Type::STRING; x.s = std::move(v); return x; }
    static Value Bool(bool b) { Value x; x.type = Type::BOOL; x.i = b ? 1 : 0; return x; }

    bool truthy() const {
        if (type == Type::NONE) return false;
        if (type == Type::INT || type == Type::BOOL) return i != 0;
        if (type == Type::STRING) return !s.empty();
        return false;
    }

    string toString() const {
        if (type == Type::INT) return to_string(i);
        if (type == Type::BOOL) return i ? "dogru" : "yanlis";
        if (type == Type::STRING) return s;
        return "null";
    }
};

/* =========================================================
   3. LEXER (Kelime ve Yorum Satýrý Analizi)
========================================================= */
enum class TokenType {
    NUMBER, STRING, IDENT,
    PLUS, MINUS, STAR, SLASH,
    EQUAL, EQUAL_EQUAL, BANG_EQUAL, GREATER, GREATER_EQUAL, LESS, LESS_EQUAL,
    LPAREN, RPAREN, LBRACE, RBRACE, COMMA, SEMI, EOF_TOK
};

struct Token { TokenType t; string lex; int line; int col; };

class Lexer {
    string src; int cur = 0; int line = 1; int col = 1;
public:
    explicit Lexer(string s) :src(std::move(s)) {}
    vector<Token> scan() {
        vector<Token> out;
        while (cur < (int)src.size()) {
            char c = src[cur];
            if (c == '\n') { cur++; line++; col = 1; continue; }
            if (isspace((unsigned char)c)) { cur++; col++; continue; }

            // Yorum Satýrlarýný Atla (//)
            if (c == '/' && cur + 1 < (int)src.size() && src[cur + 1] == '/') {
                while (cur < (int)src.size() && src[cur] != '\n') { cur++; col++; }
                continue;
            }

            if (isdigit((unsigned char)c)) { out.push_back(number()); continue; }
            if (isalpha((unsigned char)c) || c == '_' || (unsigned char)c >= 128) { out.push_back(ident()); continue; }
            if (c == '"') { out.push_back(stringLit()); continue; }

            int sc = col;
            switch (c) {
            case '+': out.push_back({ TokenType::PLUS, "+", line, sc }); cur++; col++; break;
            case '-': out.push_back({ TokenType::MINUS, "-", line, sc }); cur++; col++; break;
            case '*': out.push_back({ TokenType::STAR, "*", line, sc }); cur++; col++; break;
            case '/': out.push_back({ TokenType::SLASH, "/", line, sc }); cur++; col++; break;
            case '=': if (cur + 1 < src.size() && src[cur + 1] == '=') { out.push_back({ TokenType::EQUAL_EQUAL, "==", line, sc }); cur += 2; col += 2; }
                    else { out.push_back({ TokenType::EQUAL, "=", line, sc }); cur++; col++; } break;
            case '!': if (cur + 1 < src.size() && src[cur + 1] == '=') { out.push_back({ TokenType::BANG_EQUAL, "!=", line, sc }); cur += 2; col += 2; } break;
            case '>': if (cur + 1 < src.size() && src[cur + 1] == '=') { out.push_back({ TokenType::GREATER_EQUAL, ">=", line, sc }); cur += 2; col += 2; }
                    else { out.push_back({ TokenType::GREATER, ">", line, sc }); cur++; col++; } break;
            case '<': if (cur + 1 < src.size() && src[cur + 1] == '=') { out.push_back({ TokenType::LESS_EQUAL, "<=", line, sc }); cur += 2; col += 2; }
                    else { out.push_back({ TokenType::LESS, "<", line, sc }); cur++; col++; } break;
            case '(': out.push_back({ TokenType::LPAREN, "(", line, sc }); cur++; col++; break;
            case ')': out.push_back({ TokenType::RPAREN, ")", line, sc }); cur++; col++; break;
            case '{': out.push_back({ TokenType::LBRACE, "{", line, sc }); cur++; col++; break;
            case '}': out.push_back({ TokenType::RBRACE, "}", line, sc }); cur++; col++; break;
            case ',': out.push_back({ TokenType::COMMA, ",", line, sc }); cur++; col++; break;
            case ';': out.push_back({ TokenType::SEMI, ";", line, sc }); cur++; col++; break;
            default: cur++; col++; break; // Bilinmeyeni atla
            }
        }
        out.push_back({ TokenType::EOF_TOK,"",line,col });
        return out;
    }
private:
    Token number() { int sc = col; string v; while (cur < src.size() && isdigit(src[cur])) { v += src[cur++]; col++; } return { TokenType::NUMBER, v, line, sc }; }
    Token ident() { int sc = col; string v; while (cur < src.size() && (isalnum((unsigned char)src[cur]) || src[cur] == '_' || (unsigned char)src[cur] >= 128)) { v += src[cur++]; col++; } return { TokenType::IDENT, v, line, sc }; }
    Token stringLit() { int sc = col; cur++; col++; string v; while (cur < src.size() && src[cur] != '"') { v += src[cur++]; col++; } cur++; col++; return { TokenType::STRING, v, line, sc }; }
};

/* =========================================================
   4. ORTAM VE AST TANIMLAMALARI (Forward Declarations)
========================================================= */
struct Environment : enable_shared_from_this<Environment> {
    unordered_map<string, Value> values;
    shared_ptr<Environment> parent;
    explicit Environment(shared_ptr<Environment> p = nullptr) :parent(std::move(p)) {}

    Value get(const string& name, int line, int col) {
        if (values.count(name)) return values[name];
        if (parent) return parent->get(name, line, col);
        throw TVZError(line, col, name + " tanimli degil!");
    }
    void define(const string& name, Value v) { values[name] = v; }
    void assign(const string& name, Value v, int line, int col) {
        if (values.count(name)) { values[name] = v; return; }
        if (parent) { parent->assign(name, v, line, col); return; }
        throw TVZError(line, col, "Atama yapilamadi. " + name + " tanimli degil!");
    }
};

struct Interpreter;

struct Expr { int line = 1, col = 1; virtual ~Expr() = default; virtual Value eval(Interpreter& it) = 0; };
struct Stmt { int line = 1, col = 1; virtual ~Stmt() = default; virtual void exec(Interpreter& it) = 0; };

struct LiteralExpr : Expr { Value v; explicit LiteralExpr(Value vv) { v = std::move(vv); } Value eval(Interpreter& it) override; };
struct VarExpr : Expr { string name; VarExpr(string n, int l, int c) { name = std::move(n); line = l; col = c; } Value eval(Interpreter& it) override; };
struct AssignExpr : Expr { string name; unique_ptr<Expr> value; AssignExpr(string n, unique_ptr<Expr> v, int l, int c) { name = std::move(n); value = std::move(v); line = l; col = c; } Value eval(Interpreter& it) override; };
struct BinaryExpr : Expr { string op; unique_ptr<Expr> left; unique_ptr<Expr> right; BinaryExpr(unique_ptr<Expr> l, string o, unique_ptr<Expr> r, int ln, int c) { left = std::move(l); op = std::move(o); right = std::move(r); line = ln; col = c; } Value eval(Interpreter& it) override; };
struct CallExpr : Expr { string callee; vector<unique_ptr<Expr>> args; CallExpr(string n, vector<unique_ptr<Expr>> a, int l, int c) { callee = std::move(n); args = std::move(a); line = l; col = c; } Value eval(Interpreter& it) override; };

struct PrintStmt : Stmt { unique_ptr<Expr> e; PrintStmt(unique_ptr<Expr> x, int l, int c) { e = std::move(x); line = l; col = c; } void exec(Interpreter& it) override; };
struct VarDeclStmt : Stmt { string name; unique_ptr<Expr> init; VarDeclStmt(string n, unique_ptr<Expr> i, int l, int c) { name = std::move(n); init = std::move(i); line = l; col = c; } void exec(Interpreter& it) override; };
struct BlockStmt : Stmt { vector<unique_ptr<Stmt>> stmts; BlockStmt(vector<unique_ptr<Stmt>> s, int l, int c) { stmts = std::move(s); line = l; col = c; } void exec(Interpreter& it) override; };
struct IfStmt : Stmt { unique_ptr<Expr> cond; unique_ptr<Stmt> thenBranch; unique_ptr<Stmt> elseBranch; IfStmt(unique_ptr<Expr> c, unique_ptr<Stmt> t, unique_ptr<Stmt> e, int l, int c2) { cond = std::move(c); thenBranch = std::move(t); elseBranch = std::move(e); line = l; col = c2; } void exec(Interpreter& it) override; };
struct WhileStmt : Stmt { unique_ptr<Expr> cond; unique_ptr<Stmt> body; WhileStmt(unique_ptr<Expr> c, unique_ptr<Stmt> b, int l, int c2) { cond = std::move(c); body = std::move(b); line = l; col = c2; } void exec(Interpreter& it) override; };
struct ExprStmt : Stmt { unique_ptr<Expr> e; ExprStmt(unique_ptr<Expr> x, int l, int c) { e = std::move(x); line = l; col = c; } void exec(Interpreter& it) override; };

/* =========================================================
   5. INTERPRETER (Motorun Kalbi)
========================================================= */
struct Interpreter {
    shared_ptr<Environment> env = make_shared<Environment>();
    void execProgram(const vector<unique_ptr<Stmt>>& prog) { for (auto& s : prog) s->exec(*this); }
};

/* =========================================================
   6. AST ÝÞLEMLERÝ (Sorunu Çözen Kýsým)
========================================================= */
Value LiteralExpr::eval(Interpreter& it) { return v; }
Value VarExpr::eval(Interpreter& it) { return it.env->get(name, line, col); }
Value AssignExpr::eval(Interpreter& it) { Value val = value->eval(it); it.env->assign(name, val, line, col); return val; }
Value BinaryExpr::eval(Interpreter& it) {
    Value l = left->eval(it); Value r = right->eval(it);
    if (op == "+") return (l.type == Value::Type::INT && r.type == Value::Type::INT) ? Value::Int(l.i + r.i) : Value::Str(l.toString() + r.toString());
    if (op == "-") return Value::Int(l.i - r.i);
    if (op == "*") return Value::Int(l.i * r.i);
    if (op == "/") { if (r.i == 0) throw TVZError(line, col, "Sifira bolme hatasi!"); return Value::Int(l.i / r.i); }
    if (op == "==") return Value::Bool(l.toString() == r.toString());
    if (op == "!=") return Value::Bool(l.toString() != r.toString());
    if (op == ">") return Value::Bool(l.i > r.i);
    if (op == "<") return Value::Bool(l.i < r.i);
    return Value();
}
Value CallExpr::eval(Interpreter& it) {
    // oku() komutu: Terminalden veri almak için!
    if (callee == "oku") {
        string girdi;
        getline(cin, girdi);
        return Value::Str(girdi);
    }
    throw TVZError(line, col, callee + " adinda bir fonksiyon yok!");
}

void PrintStmt::exec(Interpreter& it) { cout << e->eval(it).toString() << "\n"; }
void VarDeclStmt::exec(Interpreter& it) { Value v; if (init) v = init->eval(it); it.env->define(name, v); }
void BlockStmt::exec(Interpreter& it) {
    auto prev = it.env; it.env = make_shared<Environment>(prev);
    try { for (auto& s : stmts) s->exec(it); }
    catch (...) { it.env = prev; throw; }
    it.env = prev;
}
void IfStmt::exec(Interpreter& it) {
    if (cond->eval(it).truthy()) thenBranch->exec(it);
    else if (elseBranch) elseBranch->exec(it);
}
void WhileStmt::exec(Interpreter& it) { while (cond->eval(it).truthy()) body->exec(it); }
void ExprStmt::exec(Interpreter& it) { e->eval(it); }

/* =========================================================
   7. PARSER (Yazým Kurallarý)
========================================================= */
class Parser {
    vector<Token> tks; int cur = 0;
public:
    explicit Parser(vector<Token> v) :tks(std::move(v)) {}
    vector<unique_ptr<Stmt>> parseProgram() {
        vector<unique_ptr<Stmt>> out;
        while (tks[cur].t != TokenType::EOF_TOK) {
            auto s = statement();
            if (s) out.push_back(std::move(s));
        }
        return out;
    }
private:
    Token advance() { return tks[cur++]; }
    bool check(TokenType t) { return tks[cur].t == t; }
    bool match(TokenType t) { if (check(t)) { cur++; return true; } return false; }
    void consume(TokenType t, const string& msg) { if (check(t)) advance(); else throw TVZError(tks[cur].line, tks[cur].col, msg); }
    bool isIdent(const string& s) { return check(TokenType::IDENT) && tks[cur].lex == s; }

    void optionalSemi() { if (check(TokenType::SEMI)) advance(); }

    unique_ptr<Stmt> statement() {
        if (isIdent("degisken") || isIdent("deg")) {
            Token kw = advance(); Token name = advance();
            unique_ptr<Expr> init; if (match(TokenType::EQUAL)) init = expression();
            optionalSemi(); return make_unique<VarDeclStmt>(name.lex, std::move(init), kw.line, kw.col);
        }
        if (isIdent("yaz")) {
            Token kw = advance(); consume(TokenType::LPAREN, "Beklenen: '('");
            auto e = expression(); consume(TokenType::RPAREN, "Beklenen: ')'");
            optionalSemi(); return make_unique<PrintStmt>(std::move(e), kw.line, kw.col);
        }
        if (isIdent("eger")) {
            Token kw = advance(); consume(TokenType::LPAREN, "Beklenen: '('");
            auto cond = expression(); consume(TokenType::RPAREN, "Beklenen: ')'");
            auto thenB = statement(); unique_ptr<Stmt> elseB;
            if (isIdent("degilse")) { advance(); elseB = statement(); }
            return make_unique<IfStmt>(std::move(cond), std::move(thenB), std::move(elseB), kw.line, kw.col);
        }
        if (isIdent("wh") || isIdent("iken")) {
            Token kw = advance(); consume(TokenType::LPAREN, "Beklenen: '('");
            auto cond = expression(); consume(TokenType::RPAREN, "Beklenen: ')'");
            return make_unique<WhileStmt>(std::move(cond), statement(), kw.line, kw.col);
        }
        if (match(TokenType::LBRACE)) {
            vector<unique_ptr<Stmt>> stmts; int l = tks[cur - 1].line; int c = tks[cur - 1].col;
            while (!check(TokenType::RBRACE) && !check(TokenType::EOF_TOK)) { auto s = statement(); if (s) stmts.push_back(std::move(s)); }
            consume(TokenType::RBRACE, "Beklenen: '}'");
            return make_unique<BlockStmt>(std::move(stmts), l, c);
        }

        auto e = expression(); optionalSemi();
        return make_unique<ExprStmt>(std::move(e), e->line, e->col);
    }

    unique_ptr<Expr> expression() { return equality(); }
    unique_ptr<Expr> equality() {
        auto left = comparison();
        while (match(TokenType::EQUAL_EQUAL) || match(TokenType::BANG_EQUAL)) { Token op = tks[cur - 1]; left = make_unique<BinaryExpr>(std::move(left), op.lex, comparison(), op.line, op.col); }
        return left;
    }
    unique_ptr<Expr> comparison() {
        auto left = term();
        while (match(TokenType::GREATER) || match(TokenType::LESS) || match(TokenType::GREATER_EQUAL) || match(TokenType::LESS_EQUAL)) { Token op = tks[cur - 1]; left = make_unique<BinaryExpr>(std::move(left), op.lex, term(), op.line, op.col); }
        return left;
    }
    unique_ptr<Expr> term() {
        auto left = factor();
        while (match(TokenType::PLUS) || match(TokenType::MINUS)) { Token op = tks[cur - 1]; left = make_unique<BinaryExpr>(std::move(left), op.lex, factor(), op.line, op.col); }
        return left;
    }
    unique_ptr<Expr> factor() {
        auto left = primary();
        while (match(TokenType::STAR) || match(TokenType::SLASH)) { Token op = tks[cur - 1]; left = make_unique<BinaryExpr>(std::move(left), op.lex, primary(), op.line, op.col); }
        return left;
    }
    unique_ptr<Expr> primary() {
        Token t = advance();
        if (t.t == TokenType::STRING) return make_unique<LiteralExpr>(Value::Str(t.lex));
        if (t.t == TokenType::NUMBER) return make_unique<LiteralExpr>(Value::Int(stoi(t.lex)));
        if (t.t == TokenType::IDENT) {
            if (t.lex == "dogru") return make_unique<LiteralExpr>(Value::Bool(true));
            if (t.lex == "yanlis") return make_unique<LiteralExpr>(Value::Bool(false));
            if (check(TokenType::LPAREN)) {
                advance(); vector<unique_ptr<Expr>> args;
                if (!check(TokenType::RPAREN)) { do { args.push_back(expression()); } while (match(TokenType::COMMA)); }
                consume(TokenType::RPAREN, "Beklenen: ')'");
                return make_unique<CallExpr>(t.lex, std::move(args), t.line, t.col);
            }
            if (check(TokenType::EQUAL)) { advance(); return make_unique<AssignExpr>(t.lex, expression(), t.line, t.col); }
            return make_unique<VarExpr>(t.lex, t.line, t.col);
        }
        if (t.t == TokenType::LPAREN) { auto e = expression(); consume(TokenType::RPAREN, "Beklenen: ')'"); return e; }
        throw TVZError(t.line, t.col, "Bilinmeyen ifade: " + t.lex);
    }
};

/* =========================================================
   8. ANA FONKSÝYON
========================================================= */
int main(int argc, char** argv) {
    if (argc < 2) { cout << "Lutfen bir .tvz dosyasi girin." << endl; return 1; }
    try {
        string src = readAllText(argv[1]);
        Lexer lx(src); Parser ps(lx.scan());
        Interpreter it; it.execProgram(ps.parseProgram());
    }
    catch (const std::exception& e) { cout << e.what() << "\n"; }
    return 0;
}