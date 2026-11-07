package excercises

import "fmt"

type Notifer interface {
	Notify(msg string) error
}

type EmailNotifier struct {
}

func (e EmailNotifier) Notify(msg string) error {
	fmt.Println("email is sent")
	return nil
}
