package excercises

import "io"

type CountingWriter struct {
	W     io.Writer
	Count int
}

func (w *CountingWriter) Write(p []byte) (int, error) {
	n, err := w.W.Write(p)
	if err != nil {
		return n, err
	}
	w.Count += n
	return n, nil

}
