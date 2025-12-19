import { Link, useLocation } from 'react-router-dom';
import { User, Home, FileText, History, Plus } from 'lucide-react';
import { cn } from '@/lib/utils';

export function Layout({ children }: { children: React.ReactNode }) {
  const location = useLocation();

  const navItems = [
    { path: '/client', label: 'Perfil Cliente', icon: User },
    { path: '/properties', label: 'Propiedades', icon: Home },
    { path: '/quotes/new', label: 'Nueva Cotización', icon: Plus },
    { path: '/quotes', label: 'Historial', icon: History },
  ];

  return (
    <div className="min-h-screen bg-gradient-to-br from-background via-background to-muted/20">
      <nav className="border-b border-border/40 bg-card/80 backdrop-blur-xl shadow-sm sticky top-0 z-50">
        <div className="container mx-auto px-4">
          <div className="flex h-16 items-center justify-between">
            <Link to="/" className="flex items-center space-x-3 group">
              <div className="h-11 w-11 rounded-xl bg-gradient-to-br from-primary via-primary to-primary-glow flex items-center justify-center shadow-lg shadow-primary/20 group-hover:shadow-xl group-hover:shadow-primary/30 transition-all">
                <FileText className="h-6 w-6 text-primary-foreground" />
              </div>
              <div>
                <h1 className="text-xl font-bold gradient-text">
                  FONDO RAIZ
                </h1>
                <p className="text-xs text-muted-foreground font-medium">Simulador de Crédito Hipotecario</p>
              </div>
            </Link>
            
            <div className="flex space-x-1">
              {navItems.map((item) => {
                const Icon = item.icon;
                const isActive = location.pathname === item.path;
                
                return (
                  <Link
                    key={item.path}
                    to={item.path}
                    className={cn(
                      "flex items-center space-x-2 rounded-xl px-4 py-2.5 text-sm font-semibold transition-all duration-300",
                      isActive
                        ? "bg-gradient-to-r from-primary to-primary-glow text-primary-foreground shadow-lg shadow-primary/25"
                        : "text-foreground/80 hover:bg-accent hover:text-accent-foreground hover:shadow-md"
                    )}
                  >
                    <Icon className="h-4 w-4" />
                    <span className="hidden sm:inline">{item.label}</span>
                  </Link>
                );
              })}
            </div>
          </div>
        </div>
      </nav>

      <main className="container mx-auto px-6 py-12 animate-fade-in">
        {children}
      </main>
    </div>
  );
}
