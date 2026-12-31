# AWS Emulator, built as the AWS Emulator User Guide shows ("Run the emulator in Docker"). AWS publishes no image, so
# the package for this machine's architecture is installed from AWS into Amazon Linux. The package must carry a valid
# signature from the AWS Emulator key (fingerprint 98BC F336 A3BE 53B7 34E9 67C5 2E5B F49B D940 F624), or the build
# stops.
FROM public.ecr.aws/amazonlinux/amazonlinux:2023-minimal
RUN curl -fsSL https://downloads.aws.com/keys/gpg/current.asc -o /tmp/aws-emulator.asc \
    && rpmkeys --import /tmp/aws-emulator.asc \
    && rpm -q gpg-pubkey --qf '%{VERSION}\n' | grep -qx d940f624 \
    && curl -fsSL "https://downloads.aws.com/aws-emulator/packages/aws-emulator/LTS/latest/aws-emulator-$(uname -m).rpm" \
      -o /tmp/aws-emulator.rpm \
    && rpmkeys --checksig /tmp/aws-emulator.rpm \
    && rpm -i /tmp/aws-emulator.rpm && rm /tmp/aws-emulator.rpm /tmp/aws-emulator.asc \
    && mkdir -p /home/emulator && chown 1000 /home/emulator
USER 1000
ENV HOME=/home/emulator EMULATOR_BIND_ADDRESS=0.0.0.0
ENTRYPOINT ["aws-emulator"]
