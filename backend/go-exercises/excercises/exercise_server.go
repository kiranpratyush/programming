package excercises

import "time"

type Server struct {
	Host    string
	Port    int
	Timeout time.Duration
	Maxconn int
}

type Option func(*Server)

func WithHost(h string) Option {
	return func(s *Server) {
		s.Host = h
	}
}
func WithPort(p int) Option {
	return func(s *Server) {
		s.Port = p
	}
}

func WithMaxconn(conn int) Option {
	return func(s *Server) {
		s.Maxconn = conn
	}
}

func CreateServer(shost string, opt ...Option) *Server {
	s := &Server{
		Host:    shost,
		Port:    80,
		Maxconn: 30,
	}
	for _, option := range opt {
		option(s)
	}
	return s
}
