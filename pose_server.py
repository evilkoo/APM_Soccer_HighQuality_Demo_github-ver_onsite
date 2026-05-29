"""
APM Goalkeeper — Pose Tracking UDP Server
-----------------------------------------
Captures webcam, runs MediaPipe Pose, and streams normalized
left/right wrist coordinates (0..1 space) to Unity over UDP.

Packet format (comma-separated, one line per frame):
    lx,ly,rx,ry,visible,lex,ley,rex,rey
    - lx,ly: left wrist normalized (0..1), origin top-left
    - rx,ry: right wrist normalized (0..1)
    - visible: 1 if at least one wrist detected, 0 otherwise
    - lex,ley: left elbow normalized (0..1) — used for wrist roll
    - rex,rey: right elbow normalized (0..1)

Default target: 127.0.0.1:5005

Run:
    python pose_server.py              # webcam 0, default port
    python pose_server.py --camera 1   # pick webcam 1
    python pose_server.py --show       # show preview window
"""
import argparse
import socket
import sys
import time

import cv2
import mediapipe as mp


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--camera", type=int, default=0, help="Webcam index")
    parser.add_argument("--host", type=str, default="127.0.0.1")
    parser.add_argument("--port", type=int, default=5005)
    parser.add_argument("--show", action="store_true", help="Show preview window")
    parser.add_argument("--mirror", action="store_true", default=True,
                        help="Flip horizontally so user sees a mirror (default on)")
    parser.add_argument("--no-mirror", dest="mirror", action="store_false")
    args = parser.parse_args()

    mp_pose = mp.solutions.pose
    mp_draw = mp.solutions.drawing_utils

    cap = cv2.VideoCapture(args.camera)
    if not cap.isOpened():
        print(f"[ERROR] Cannot open webcam {args.camera}", file=sys.stderr)
        sys.exit(1)

    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    target = (args.host, args.port)

    pose = mp_pose.Pose(
        model_complexity=1,           # 0=lite, 1=full, 2=heavy. 1 is a good balance.
        smooth_landmarks=True,
        min_detection_confidence=0.5,
        min_tracking_confidence=0.5,
    )

    LEFT_WRIST = mp_pose.PoseLandmark.LEFT_WRIST.value
    RIGHT_WRIST = mp_pose.PoseLandmark.RIGHT_WRIST.value
    LEFT_ELBOW  = mp_pose.PoseLandmark.LEFT_ELBOW.value
    RIGHT_ELBOW = mp_pose.PoseLandmark.RIGHT_ELBOW.value

    print(f"[INFO] Streaming pose to udp://{args.host}:{args.port}")
    print(f"[INFO] Camera index: {args.camera}, mirror: {args.mirror}")
    print(f"[INFO] Press ESC or Ctrl-C to stop.")

    frames = 0
    last_report = time.time()

    try:
        while True:
            ok, frame = cap.read()
            if not ok:
                continue

            if args.mirror:
                frame = cv2.flip(frame, 1)

            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            results = pose.process(rgb)

            lx = ly = rx = ry = 0.0
            lex = ley = rex = rey = 0.0
            visible = 0
            if results.pose_landmarks:
                lm = results.pose_landmarks.landmark
                l = lm[LEFT_WRIST]
                r = lm[RIGHT_WRIST]
                le = lm[LEFT_ELBOW]
                re = lm[RIGHT_ELBOW]
                # Only trust landmarks with reasonable visibility.
                if l.visibility > 0.3 or r.visibility > 0.3:
                    visible = 1
                    lx, ly = float(l.x), float(l.y)
                    rx, ry = float(r.x), float(r.y)
                    lex, ley = float(le.x), float(le.y)
                    rex, rey = float(re.x), float(re.y)

            packet = (f"{lx:.4f},{ly:.4f},{rx:.4f},{ry:.4f},{visible},"
                      f"{lex:.4f},{ley:.4f},{rex:.4f},{rey:.4f}\n")
            try:
                sock.sendto(packet.encode("utf-8"), target)
            except Exception as e:
                print(f"[WARN] send failed: {e}")

            if args.show:
                if results.pose_landmarks:
                    mp_draw.draw_landmarks(
                        frame, results.pose_landmarks, mp_pose.POSE_CONNECTIONS
                    )
                # Draw big markers on wrists so you can eyeball tracking quality
                h, w = frame.shape[:2]
                if visible:
                    cv2.circle(frame, (int(lx * w), int(ly * h)), 14, (0, 255, 255), 3)
                    cv2.circle(frame, (int(rx * w), int(ry * h)), 14, (0, 128, 255), 3)
                cv2.putText(frame, f"APM Pose Server  {args.host}:{args.port}",
                            (12, 28), cv2.FONT_HERSHEY_SIMPLEX, 0.7, (0, 255, 0), 2)
                cv2.imshow("APM Pose Server - press ESC to quit", frame)
                if cv2.waitKey(1) & 0xFF == 27:
                    break

            frames += 1
            now = time.time()
            if now - last_report > 2.0:
                fps = frames / (now - last_report)
                print(f"[INFO] {fps:5.1f} fps | last visible={visible}")
                frames = 0
                last_report = now

    except KeyboardInterrupt:
        print("\n[INFO] interrupted by user")
    finally:
        cap.release()
        if args.show:
            cv2.destroyAllWindows()
        sock.close()
        pose.close()


if __name__ == "__main__":
    main()
