package main

import (
	"fmt"
	"go-exercises/excercises"
	"io"
	"os"
	"strings"
)

func main() {
	fmt.Println("Hello world")
	cw := &excercises.CountingWriter{W: os.Stdout}
	fmt.Fprintf(cw, "Hello %s \n", "go")
	io.Copy(cw, strings.NewReader("more text \n"))
	fmt.Println("bytes written:", cw.Count)
}
