// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:0af0; signature and types are provisional.
// Calls: [GDI::DELETEDC, GDI::DELETEMETAFILE, GDI::DELETEOBJECT, USER::DESTROYMENU, USER::GETMENU]
// Callers: [FUN_1000_0000, WNDPROC]

void __cdecl16far FUN_1008_0af0(void)

{
  int *piVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 uVar3;
  int local_8;
  
  local_8 = 0;
  piVar1 = (int *)&DAT_10d8_3d12;
  do {
    uVar2 = unaff_CS;
    if (*piVar1 != 0) {
      uVar2 = 0x32f0;
      DELETEOBJECT(unaff_CS,*piVar1);
    }
    piVar1 = piVar1 + 1;
    unaff_CS = uVar2;
  } while (piVar1 < (int *)&DAT_10d8_3d22);
  piVar1 = (int *)&DAT_10d8_4f2a;
  do {
    uVar3 = uVar2;
    if (*piVar1 != 0) {
      uVar3 = 0x32f0;
      DELETEOBJECT(uVar2,*piVar1);
    }
    piVar1 = piVar1 + 1;
    uVar2 = uVar3;
  } while (piVar1 < (int *)&DAT_10d8_4f42);
  DELETEOBJECT(uVar3,DAT_10d8_4f44);
  if (DAT_10d8_3cf2 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cf2);
  }
  if (DAT_10d8_3cf8 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cf8);
  }
  if (DAT_10d8_3cf4 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cf4);
  }
  if (DAT_10d8_3cf6 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cf6);
  }
  if (DAT_10d8_3d00 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3d00);
  }
  if (DAT_10d8_3cfa != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cfa);
  }
  if (DAT_10d8_3cfc != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cfc);
  }
  if (DAT_10d8_3cfe != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3cfe);
  }
  if (DAT_10d8_3d02 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3d02);
  }
  if (DAT_10d8_3d04 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3d04);
  }
  if (DAT_10d8_42e4 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_42e4);
  }
  if (DAT_10d8_4fc2 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4fc2);
  }
  if (DAT_10d8_4a62 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4a62);
  }
  if (DAT_10d8_3d08 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3d08);
  }
  if (DAT_10d8_4fba != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4fba);
  }
  if (DAT_10d8_4fb8 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4fb8);
  }
  if (DAT_10d8_4d72 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4d72);
  }
  if (DAT_10d8_4a1c != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_4a1c);
  }
  if (DAT_10d8_3d94 != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_3d94);
  }
  piVar1 = (int *)&DAT_10d8_4d76;
  do {
    if (*piVar1 != 0) {
      DELETEOBJECT(0x32f0,*piVar1);
    }
    piVar1 = piVar1 + 1;
  } while (piVar1 < (int *)&DAT_10d8_4dc0);
  if (DAT_10d8_4242 != 0) {
    DELETEDC(0x32f0,DAT_10d8_4242);
  }
  if (DAT_10d8_4244 != 0) {
    DELETEDC(0x32f0,DAT_10d8_4244);
  }
  if (DAT_10d8_424a != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_424a);
  }
  if (DAT_10d8_424c != 0) {
    DELETEOBJECT(0x32f0,DAT_10d8_424c);
  }
  if (DAT_10d8_4dc6 != 0) {
    local_8 = GETMENU(0x32f0,DAT_10d8_4dc6);
  }
  if ((DAT_10d8_4fc8 != 0) && (DAT_10d8_4fc8 != local_8)) {
    DESTROYMENU(0x32f0,DAT_10d8_4fc8);
  }
  if ((DAT_10d8_4e90 != 0) && (DAT_10d8_4e90 != local_8)) {
    DESTROYMENU(0x32f0,DAT_10d8_4e90);
  }
  if ((DAT_10d8_3d36 != 0) && (local_8 != DAT_10d8_3d36)) {
    DESTROYMENU(0x32f0,DAT_10d8_3d36);
  }
  if (DAT_10d8_4ef2 != 0) {
    DELETEMETAFILE(0x32f0,DAT_10d8_4ef2);
  }
  if (DAT_10d8_4f46 != 0) {
    DELETEMETAFILE(0x32f0,DAT_10d8_4f46);
  }
  return;
}


