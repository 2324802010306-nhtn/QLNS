from deepface import DeepFace
import sys

img1 = sys.argv[1]
img2 = sys.argv[2]

try:
    result = DeepFace.verify(img1, img2, model_name="Facenet")

    if result["verified"]:
        print("MATCH")
    else:
        print("NOT_MATCH")

except:
    print("ERROR")